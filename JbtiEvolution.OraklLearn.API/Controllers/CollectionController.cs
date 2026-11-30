using JbtiEvolution.BnonAI.API;
using JbtiEvolution.OraklLearn.API.Models;
using JbtiEvolution.OraklLearn.API.SwaggerExamples;
using JbtiEvolution.OraklLearn.Connectors.AzureBlob;
using JbtiEvolution.OraklLearn.Instance.Core.Mutex;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Swashbuckle.AspNetCore.Annotations;
using Swashbuckle.AspNetCore.Filters;
using System.Text.Json;

namespace JbtiEvolution.OraklLearn.API.Controllers
{
    [SwaggerTag(description: "The API retrieves the user's collection of books and exams, listing available titles along with their unique identifiers.")]
    [Authorize]
    [ApiController]
    [Route("[controller]")]
    public class CollectionController : ControllerBase
    {
        private const string DefaultBookImageBlobName = "common/images/front-book-magicbox.png";

        private readonly ServiceBusQueueModel _indexerQueue;

        private readonly AzBlobStorage _catalogStorage;

        public CollectionController(
            IOptions<OpenIdSettings> openIdSettings,
            IOptions<ApiSettingsDto> apiSettings,
            IOptions<StorageSettings> storageSettings,
            IOptions<IndexerSettings> indexerSettings,
            IOptions<ServiceBusDto> serviceBusSettings) : base(openIdSettings, apiSettings, storageSettings, serviceBusSettings)
        {
            _catalogStorage = new(new(storageSettings.Value.AccountName, storageSettings.Value.CatalogContainer,
                storageSettings.Value.AccountKey))
            {
                ExpiryMinutes = apiSettings.Value.BookContentSasMinutes
            };

            _indexerQueue = serviceBusSettings.Value.Queues.First(q => q.QueueName.Equals(indexerSettings.Value.QueueName));
        }


        [HttpGet("books")]
        [SwaggerOperation("Get the user's collection of books.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language contains an invalid value.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled.")]
        [SwaggerResponse(HttpCodes.OK, "All books accessible to the user.", typeof(CollectionResponse))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(CollectionBookResponseExample))]
        [Produces("application/json")]
        public IActionResult GetBooks(
            [SwaggerParameter(Required =true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out UserProfile? profile, out _)) return responsePr;

            profile!.Collection = profile!.Collection.Where(book => book.Kind == ContentKinds.Book).Reverse().ToList();

            CollectionResponse response = new()
            {
                Items = [.. profile!.Collection]
            };

            return new OkObjectResult(response);
        }


        [HttpGet("book/{bid}")]
        [SwaggerOperation("Get the book content of an item from the user's collection.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language contains an invalid value.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled.")]
        [SwaggerResponse(HttpCodes.NotFound, "The book could not be found in the user's collection.")]
        [SwaggerResponse(HttpCodes.OK, "The content of the book.", typeof(BookDto))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(BookExample))]
        [Produces("application/json")]
        public IActionResult GetBook(
            [SwaggerParameter(Required =true)]
            [FromHeader]
            string language,

            [SwaggerParameter(Required =true)]
            [FromRoute]
            Guid bid)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out UserProfile? profile, out _)) return responsePr;

            var item = profile!.Collection
                .FirstOrDefault(book => book.Kind == ContentKinds.Book && book.Bid == bid);

            if (item == null)
                return NotFound();

            if (!CanReadBook(bid, out Book? book, out var result))
                return result;

            // Older books and books created without a cover image do not have an
            // ImageUri. Give them the same default cover used by the generator,
            // then let the normal path produce a catalog SAS URL for the browser.
            if (string.IsNullOrWhiteSpace(book!.ImageUri?.Uri))
                book.ImageUri = new(DefaultBookImageBlobName, StorageScopes.Public);

            CanCreateSas(_catalogStorage, book!);


            // Clone the internal book structure. Serialization will ignore unpublished properties.
            var dto = JsonTool.Copy<BookDto, Book?>(book)!;


            // > The URL reference has a different structure and cannot be copied through serialization.
            dto.AudioUrl = book!.AudioUri?.Uri;
            dto.ImageUrl = book.ImageUri?.Uri;

            for (int s = 0; s < book.Sections.Count; s++)
                for (int c = 0; c < book.Sections[s].Chapters.Count; c++)
                {
                    dto.Sections![s].Chapters![c].AudioUrl =
                        book.Sections[s].Chapters[c].AudioUri?.Uri;

                    dto.Sections![s].Chapters![c].AudioSynchronizationUrl =
                        book.Sections[s].Chapters[c].AudioSynchronizationUri?.Uri;

                    dto.Sections![s].Chapters![c].ImageUrl =
                        book.Sections[s].Chapters[c].ImageUri?.Uri;
                }

            return new OkObjectResult(dto);
        }


        [HttpGet("book/{bid}/chapter/{chapterIndex}/audio-synchronization")]
        [SwaggerOperation("Get the word-timing sidecar for a book chapter.")]
        [SwaggerResponse(HttpCodes.NotFound, "The book, chapter, or synchronization file could not be found.")]
        [SwaggerResponse(HttpCodes.OK, "The word-timing sidecar associated with the chapter audio.")]
        [Produces("application/json")]
        public IActionResult GetChapterAudioSynchronization(
            [SwaggerParameter(Required = true)]
            [FromHeader]
            string language,

            [SwaggerParameter(Required = true)]
            [FromRoute]
            Guid bid,

            [SwaggerParameter(Required = true)]
            [FromRoute]
            int chapterIndex)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out UserProfile? profile, out _)) return responsePr;

            var item = profile!.Collection
                .FirstOrDefault(book => book.Kind == ContentKinds.Book && book.Bid == bid);

            if (item == null)
                return NotFound();

            if (!CanReadBook(bid, out Book? book, out var result))
                return result;

            Chapter? chapter = book!.Sections
                .SelectMany(section => section.Chapters)
                .FirstOrDefault(value => value.Index == chapterIndex);

            if (chapter?.AudioSynchronizationUri?.Uri == null)
                return NotFound();

            LogTracer tracer = new();
            string json = _catalogStorage.ReadJson(tracer, chapter.AudioSynchronizationUri.Uri, chapter.TaskId);

            if (string.IsNullOrWhiteSpace(json))
                return NotFound();

            return Content(json, "application/json");
        }


        [RequiredUnlockedDataMutex(ObjectExtensions.Mutex_DataIntegrity)]
        [HttpDelete("book/{bid}")]
        [SwaggerOperation("Delete a book from the user's collection.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language contains an invalid value.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled.")]
        [SwaggerResponse(HttpCodes.NotFound, "The book could not be found in the user's collection.")]
        [SwaggerResponse(HttpCodes.OK, "The book has been deleted successfully.")]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [Produces("application/json")]
        public async Task<IActionResult> DeleteBook(
            [SwaggerParameter(Required = true)]
            [FromHeader]
            string language,

            [SwaggerParameter(Required = true)]
            [FromRoute]
            Guid bid)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadProfileWithETag(userId!, out IActionResult? responsePr, out UserProfile? profile, out string? eTag)) return responsePr;

            var item = profile!.Collection
                .FirstOrDefault(book => book.Kind == ContentKinds.Book && book.Bid == bid);

            if (item == null)
                return NotFound();

            // The user must unpublish the book before it can be deleted
            if (item.IsPublished)
                return BadRequest(new ResultMessageDto(ApiCodes.CanNotDeletePublishedBook, Properties.Resources.CanNotDeletePublishedBook));

            // Remove the book from the collection
            profile.Collection = [.. profile.Collection.Where(book => !(book.Kind == ContentKinds.Book && book.Bid == bid))];


            // First, update the profile by removing the book linked to the catalog
            if (item.IsCatalogLinked)
            {
                profile.Events.Add(new UserProfileEvent()
                {
                    Date = DateTime.UtcNow,
                    ConfirmedDate = DateTime.UtcNow,
                    TransactionId = Guid.NewGuid(),
                    Message = string.Format(Properties.Resources.EventUnlinkedBook, item.Title, item.Bid)
                });
            }
            else
            {
                profile.Events.Add(new UserProfileEvent()
                {
                    Date = DateTime.UtcNow,
                    ConfirmedDate = DateTime.UtcNow,
                    TransactionId = Guid.NewGuid(),
                    Message = string.Format(Properties.Resources.EventDeletedBook, item.Title, item.Bid)
                });
            }

            if (!CanUpdateUserProfile(userId!, profile, eTag, out IActionResult? updateResult))
                return updateResult;


            // Then, unlink or delete the book...
            if (item.IsCatalogLinked)
            {
                // Since the user is not the book's editor, unregister the profile linked to the book.
                // Note that Catalog-linked means the user linked to a published book created by another user.
                ProfileRelationshipCommandMessage message = new(Guid.NewGuid(),
                    IndexingContentKind.Book,
                    item.Bid,
                    userId,
                    LinkingMode.Linking,
                    OperationType.Remove,
                    InteractionScope.User);

                IActionResult? sendResult = await TrySendMessageAsync(_indexerQueue.ConnectionString, _indexerQueue.QueueName, message);

                if (sendResult != null)
                    return sendResult;
            }
            else
                // Delete the book and its associated resources if the user is the editor.
                _catalogStorage.DeleteWithPrefix(new LogTracer(), bid.ToString());


            return Ok();
        }


        [RequiredUnlockedDataMutex(ObjectExtensions.Mutex_DataIntegrity)]
        [HttpPost("book/{bid}/link")]
        [SwaggerOperation("Link a book from the catalog to the user's collection.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language contains an invalid value.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled.")]
        [SwaggerResponse(HttpCodes.NotFound, "The book could not be found in the catalog.")]
        [SwaggerResponse(HttpCodes.OK, "The book has been linked successfully.")]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [Produces("application/json")]
        public async Task<IActionResult> LinkBook(
            [SwaggerParameter(Required = true)]
            [FromHeader]
            string language,

            [SwaggerParameter(Required = true)]
            [FromRoute]
            Guid bid)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadProfileWithETag(userId!, out IActionResult? responsePr, out UserProfile? profile, out string? eTag)) return responsePr;
            if (!CanReadBook(bid, out Book? book, out IActionResult? responseBr)) return responseBr;

            var item = profile!.Collection
                .FirstOrDefault(book => book.Kind == ContentKinds.Book && book.Bid == bid);

            if (item != null)
                return new ConflictResult(); // Either the book is already linked, or the user is the book’s editor.


            // First, update the profile with the book linked to the catalog
            var linkedBook = book!;
            profile.Collection.Add(new UserContent()
            {
                Bid = linkedBook.Bid,
                Created = linkedBook.Created,
                IsCatalogLinked = true,
                IsPublished = false,
                Kind = ContentKinds.Book,
                Title = linkedBook.Title!
            });

            profile.Events.Add(new UserProfileEvent()
            {
                Date = DateTime.UtcNow,
                ConfirmedDate = DateTime.UtcNow,
                TransactionId = Guid.NewGuid(),
                Message = string.Format(Properties.Resources.EventLinkedBook, linkedBook.Title, linkedBook.Bid)
            });

            if (!CanUpdateUserProfile(userId!, profile, eTag, out IActionResult? updateResult))
                return updateResult;


            // Next, register the profile linked to the book
            ProfileRelationshipCommandMessage message = new(Guid.NewGuid(),
                IndexingContentKind.Book,
                linkedBook.Bid,
                userId,
                LinkingMode.Linking,
                OperationType.Apply,
                InteractionScope.User);

            IActionResult? sendResult = await TrySendMessageAsync(_indexerQueue.ConnectionString, _indexerQueue.QueueName, message);

            if (sendResult != null)
                return sendResult;

            return Ok();
        }


        [RequiredUnlockedDataMutex(ObjectExtensions.Mutex_DataIntegrity)]
        [HttpPost("exam/{eid}/link")]
        [SwaggerOperation("Link an exam from the catalog to the user's collection.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language contains an invalid value.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled.")]
        [SwaggerResponse(HttpCodes.NotFound, "The exam could not be found in the catalog.")]
        [SwaggerResponse(HttpCodes.OK, "The exam has been linked successfully.")]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [Produces("application/json")]
        public async Task<IActionResult> LinkExam(
            [SwaggerParameter(Required = true)]
            [FromHeader]
            string language,

            [SwaggerParameter(Required = true)]
            [FromRoute]
            Guid eid)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadProfileWithETag(userId!, out IActionResult? responsePr, out UserProfile? profile, out string? eTag)) return responsePr;
            if (!CanReadExam(eid, out Exam? exam, _catalogStorage, out IActionResult? responseEr)) return responseEr;

            var item = profile!.Collection
                .FirstOrDefault(exam => exam.Kind == ContentKinds.Exam && exam.Bid == eid);

            if (item != null)
                return new ConflictResult(); // Either the exam is already linked, or the user is the book’s editor.


            // First, update the profile with the exam linked to the catalog
            var linkedExam = exam!;
            profile.Collection.Add(new UserContent()
            {
                Bid = linkedExam.Eid,
                Created = linkedExam.Date!.Value,
                IsCatalogLinked = true,
                IsPublished = false,
                Kind = ContentKinds.Exam,
                Title = linkedExam.Title!
            });

            profile.Events.Add(new UserProfileEvent()
            {
                Date = DateTime.UtcNow,
                ConfirmedDate = DateTime.UtcNow,
                TransactionId = Guid.NewGuid(),
                Message = string.Format(Properties.Resources.EventLinkedExam, linkedExam.Title, linkedExam.Bid)
            });

            if (!CanUpdateUserProfile(userId!, profile, eTag, out IActionResult? updateResult))
                return updateResult;


            // Next, register the profile linked to the exam
            ProfileRelationshipCommandMessage message = new(Guid.NewGuid(),
                IndexingContentKind.Exam,
                linkedExam.Eid,
                userId,
                LinkingMode.Linking,
                OperationType.Apply,
                InteractionScope.User);

            IActionResult? sendResult = await TrySendMessageAsync(_indexerQueue.ConnectionString, _indexerQueue.QueueName, message);

            if (sendResult != null)
                return sendResult;

            return Ok();
        }


        [HttpGet("book/{bid}/pdf")]
        [SwaggerOperation("Get the book in PDF format from the user's collection.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language contains an invalid value.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled.")]
        [SwaggerResponse(HttpCodes.NotFound, "The book could not be found in the user's collection.")]
        [SwaggerResponse(HttpCodes.OK, "The content of the book.", typeof(BookPdfReference))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(BookPdfReferenceExample))]
        [Produces("application/json")]
        public IActionResult GetPdfBook(
            [SwaggerParameter(Required =true)]
            [FromHeader]
            string language,

            [SwaggerParameter(Required =true)]
            [FromRoute]
            Guid bid)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out UserProfile? profile, out _)) return responsePr;

            var item = profile!.Collection
                .FirstOrDefault(book => book.Kind == ContentKinds.Book && book.Bid == bid);

            if (item == null)
            {
                Console.WriteLine($"{bid} could not be found from the user profile"); ;
                return NotFound();
            }

            LogTracer tracer = new();

            try
            {
                return new OkObjectResult(new BookPdfReference()
                {
                    Url = _catalogStorage.GetUrl(tracer, $"{bid}.{ObjectExtensions.ReleasedPdf}")
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine(JsonTool.From(ex));
                return BadRequest();
            }
        }

        [HttpGet("book/{bid}/epub")]
        [SwaggerOperation("Get the book in EPUB format from the user's collection.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language contains an invalid value.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled.")]
        [SwaggerResponse(HttpCodes.NotFound, "The book could not be found in the user's collection.")]
        [SwaggerResponse(HttpCodes.OK, "The content of the book.", typeof(BookEpubReference))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(BookEpubReferenceExample))]
        [Produces("application/json")]
        public IActionResult GetEpubBook(
            [SwaggerParameter(Required = true)]
            [FromHeader]
            string language,

            [SwaggerParameter(Required = true)]
            [FromRoute]
            Guid bid)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out UserProfile? profile, out _)) return responsePr;

            var item = profile!.Collection
                .FirstOrDefault(book => book.Kind == ContentKinds.Book && book.Bid == bid);

            if (item == null)
            {
                Console.WriteLine($"{bid} could not be found from the user profile");
                return NotFound();
            }

            LogTracer tracer = new();

            try
            {
                return new OkObjectResult(new BookEpubReference()
                {
                    // Use the same storage signer and expiry as the PDF endpoint.
                    Url = _catalogStorage.GetUrl(tracer, $"{bid}.{ObjectExtensions.ReleasedEpub}")
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine(JsonTool.From(ex));
                return BadRequest();
            }
        }


        [HttpGet("exams")]
        [SwaggerOperation("Get the user's collection of exams.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language contains an invalid value.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled.")]
        [SwaggerResponse(HttpCodes.OK, "All exams accessible to the user.", typeof(CollectionResponse))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(CollectionExamResponseExample))]
        [Produces("application/json")]
        public IActionResult GetExams(
            [SwaggerParameter(Required =true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out UserProfile? profile, out _)) return responsePr;

            profile!.Collection = profile!.Collection.Where(book => book.Kind == ContentKinds.Exam).Reverse().ToList();

            CollectionResponse response = new()
            {
                Items = [.. profile!.Collection]
            };

            return new OkObjectResult(response);
        }

        [RequiredUnlockedDataMutex(ObjectExtensions.Mutex_DataIntegrity)]
        [HttpDelete("exam/{eid}")]
        [SwaggerOperation("Delete an exam from the user's collection.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language contains an invalid value.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled.")]
        [SwaggerResponse(HttpCodes.NotFound, "The exam could not be found in the user's collection.")]
        [SwaggerResponse(HttpCodes.OK, "The exam has been deleted successfully.")]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [Produces("application/json")]
        public async Task<IActionResult> DeleteExam(
            [SwaggerParameter(Required = true)]
            [FromHeader]
            string language,

            [SwaggerParameter(Required = true)]
            [FromRoute]
            Guid eid)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadProfileWithETag(userId!, out IActionResult? responsePr, out UserProfile? profile, out string? eTag)) return responsePr;

            var item = profile!.Collection
                .FirstOrDefault(exam => exam.Kind == ContentKinds.Exam && exam.Bid == eid);

            if (item == null)
                return NotFound();

            // The user must unpublish the exam before it can be deleted.
            if (item.IsPublished)
                return BadRequest(new ResultMessageDto(ApiCodes.CanNotDeletePublishedExam, Properties.Resources.CanNotDeletePublishedExam));

            // Remove the exam from the collection
            profile.Collection = [.. profile.Collection.Where(exam => !(exam.Kind == ContentKinds.Exam && exam.Bid == eid))];


            // First, update the profile by removing the exam linked to the catalog
            if (item.IsCatalogLinked)
            {
                profile.Events.Add(new UserProfileEvent()
                {
                    Date = DateTime.UtcNow,
                    ConfirmedDate = DateTime.UtcNow,
                    TransactionId = Guid.NewGuid(),
                    Message = string.Format(Properties.Resources.EventUnlinkedExam, item.Title, item.Bid)
                });
            }
            else
            {
                profile.Events.Add(new UserProfileEvent()
                {
                    Date = DateTime.UtcNow,
                    ConfirmedDate = DateTime.UtcNow,
                    TransactionId = Guid.NewGuid(),
                    Message = string.Format(Properties.Resources.EventDeletedExam, item.Title, item.Bid)
                });
            }

            if (!CanUpdateUserProfile(userId!, profile, eTag, out IActionResult? updateResult))
                return updateResult;


            // Then, unlink or delete the book...
            if (item.IsCatalogLinked)
            {
                // Since the user is not the exam's editor, unregister the profile linked to the exam.
                // Note that Catalog-linked means the user linked to a published exam created by another user.
                ProfileRelationshipCommandMessage message = new(Guid.NewGuid(),
                    IndexingContentKind.Exam,
                    item.Bid,
                    userId,
                    LinkingMode.Linking,
                    OperationType.Remove,
                    InteractionScope.User);

                IActionResult? sendResult = await TrySendMessageAsync(_indexerQueue.ConnectionString, _indexerQueue.QueueName, message);

                if (sendResult != null)
                    return sendResult;
            }
            else
                // Delete the exam and its associated resources if the user is the editor.
                _catalogStorage.DeleteWithPrefix(new LogTracer(), eid.ToString());


            return Ok();
        }


        /// <summary>
        /// Try to load the book content from the storage
        /// </summary>
        private bool CanReadBook(Guid bid, out Book? book, out IActionResult? result)
        {
            book = null;

            LogTracer tracer = new();
            string json = _catalogStorage.ReadJson(tracer, $"{bid}.{ObjectExtensions.ReleasedMarkdown}");

            if (json == null || tracer.Logs.Any(t => t.Code == AzBlobCodes.AzureBlobStorageReadException2))
            {
                result = new NotFoundResult();
                return false;
            }

            try
            {
                book = JsonTool.To<Book>(json);
            }
            catch (JsonException)
            {
                result = InvalidStoredJsonDataResult();
                return false;
            }

            if (book is null)
            {
                result = InvalidStoredJsonDataResult();
                return false;
            }

            result = null;
            return true;
        }
    }
}
