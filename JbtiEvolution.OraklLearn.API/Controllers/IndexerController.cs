using JbtiEvolution.OraklLearn.API.Models;
using JbtiEvolution.OraklLearn.API.Models._Indexer;
using JbtiEvolution.OraklLearn.API.SwaggerExamples;
using JbtiEvolution.OraklLearn.Connectors.AzureBlob;
using JbtiEvolution.OraklLearn.Core;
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
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace JbtiEvolution.OraklLearn.API.Controllers
{
    [SwaggerTag(description: "The Index API allows users to manage books and exams that are indexed for everyone.")]
    [Authorize]
    [ApiController]
    [Route("[controller]")]
    public class IndexerController : ControllerBase
    {
        private readonly ServiceBusQueueModel _indexerQueue;
        private readonly AzBlobStorage _catalogStorage;

        public IndexerController(
            IOptions<OpenIdSettings> openIdSettings,
            IOptions<ApiSettingsDto> apiSettings,
            IOptions<StorageSettings> storageSettings,
            IOptions<IndexerSettings> indexerSettings,
            IOptions<ServiceBusDto> serviceBusSettings)
            : base(openIdSettings, apiSettings, storageSettings, serviceBusSettings)
        {
            _indexerQueue = serviceBusSettings.Value.Queues.First(q => q.QueueName.Equals(indexerSettings.Value.QueueName));

            _catalogStorage = new(new(storageSettings.Value.AccountName,
                storageSettings.Value.CatalogContainer, storageSettings.Value.AccountKey))
            {
                ExpiryMinutes = apiSettings.Value.BookContentSasMinutes
            };
        }


        /// <param name="request">The user-provided information about the book.</param>
        [RequiredUnlockedDataMutex(ObjectExtensions.Mutex_DataIntegrity)]
        [HttpPost]
        [SwaggerOperation("Publish a book or an exam to the global index.",
            Tags = new[] { "Indexer" })]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language or settings contain invalid values.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled.")]
        [SwaggerResponse(HttpCodes.OK, "Indexation command sent to the indexer.")]
        [SwaggerRequestExample(typeof(IndexAppendBookRequest), typeof(IndexAppendBookRequestExample))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [Produces("application/json")]
        public async Task<IActionResult> Post(
            [SwaggerParameter(Required =true)]
            [FromBody]
            IndexAppendBookRequest request,

            [SwaggerParameter(Required =true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out UserProfile? profile, out string? eTag)) return responsePr;

            var item = profile!.Collection
                .FirstOrDefault(book => (book.Kind == ContentKinds.Book || book.Kind == ContentKinds.Exam) && book.Bid == request.BID);

            if (item == null)
                return NotFound();

            if (item!.IsPublished)
                return BadRequest(new ResultMessageDto { Message = Properties.Resources.ContentAlreadyPublished });


            byte[] sigByt = [];
            IndexingCommandContent content;

            if (item.Kind == ContentKinds.Book)
            {
                if (!CanReadBook(request.BID, out Book? book, _catalogStorage, out var result))
                    return result;

                byte[] buffer = Encoding.UTF8.GetBytes(JsonTool.From(book));
                sigByt = SHA256.HashData(buffer);

                content = new IndexingCommandContent(userId, request.BID, IndexingContentKind.Book);
            }
            else if (item.Kind == ContentKinds.Exam)
            {
                if (!CanReadExam(request.BID, out Exam? exam, _catalogStorage, out var result))
                    return result;

                byte[] buffer = Encoding.UTF8.GetBytes(JsonTool.From(exam));
                sigByt = SHA256.HashData(buffer);

                content = new IndexingCommandContent(userId, request.BID, IndexingContentKind.Exam);
            }
            else
                return BadRequest(new
                {
                    Message = string.Format(Properties.Resources.UnsupportedContentKind,
                        typeof(ContentKinds).Name, item.Kind)
                });


            // Index the book to the catalog
            IndexingCommandMessage publishedMessage = new(Guid.NewGuid(), content, IndexationAction.Index);
            IActionResult? sendResult = await TrySendMessageAsync(_indexerQueue.ConnectionString, _indexerQueue.QueueName, publishedMessage);

            if (sendResult != null)
                return sendResult;


            // If the writting of the user profile fails, we don't want to rollback the indexation
            // command because the indexer will process the command anyway. The worse case, the user
            // should request a subsequent indexation command and the indexer will manage the colision.
            item.IsPublished = true;
            CanWriteUserProfile(new LogTracer(), userId, profile, eTag);

            return Ok();
        }

        /// <param name="request">The user-provided information about the book.</param>
        [RequiredUnlockedDataMutex(ObjectExtensions.Mutex_DataIntegrity)]
        [HttpDelete]
        [SwaggerOperation("Remove a published book or exam from the catalog.",
            Tags = new[] { "Indexer" })]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language or settings contain invalid values.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled.")]
        [SwaggerResponse(HttpCodes.OK, "Indexation command sent to the indexer.")]
        [SwaggerRequestExample(typeof(IndexAppendBookRequest), typeof(IndexAppendBookRequestExample))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [Produces("application/json")]
        public async Task<IActionResult> Delete(
            [SwaggerParameter(Required =true)]
            [FromBody]
            IndexAppendBookRequest request,

            [SwaggerParameter(Required =true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out UserProfile? profile, out string? eTag)) return responsePr;

            var item = profile!.Collection
                .FirstOrDefault(book => (book.Kind == ContentKinds.Book || book.Kind == ContentKinds.Exam) && book.Bid == request.BID);

            if (item == null)
                return NotFound();

            if (!item!.IsPublished)
                return BadRequest(new ResultMessageDto { Message = Properties.Resources.ContentNotPublished });


            byte[] sigByt = [];
            IndexingCommandContent content;

            if (item.Kind == ContentKinds.Book)
            {
                if (!CanReadBook(request.BID, out Book? book, _catalogStorage, out var result))
                    return result;

                byte[] buffer = Encoding.UTF8.GetBytes(JsonTool.From(book));
                sigByt = SHA256.HashData(buffer);

                content = new IndexingCommandContent(userId, request.BID, IndexingContentKind.Book);
            }
            else if (item.Kind == ContentKinds.Exam)
            {
                if (!CanReadExam(request.BID, out Exam? exam, _catalogStorage, out var result))
                    return result;

                byte[] buffer = Encoding.UTF8.GetBytes(JsonTool.From(exam));
                sigByt = SHA256.HashData(buffer);

                content = new IndexingCommandContent(userId, request.BID, IndexingContentKind.Exam);
            }
            else
                return BadRequest(new
                {
                    Message = string.Format(Properties.Resources.UnsupportedContentKind,
                        typeof(ContentKinds).Name, item.Kind)
                });


            // Unindex the content from the catalog
            IndexingCommandMessage publisherMessage = new(Guid.NewGuid(), content, IndexationAction.Unindex);
            IActionResult? sendResult = await TrySendMessageAsync(_indexerQueue.ConnectionString, _indexerQueue.QueueName, publisherMessage);

            if (sendResult != null)
                return sendResult;


            // If the writting of the user profile fails, we don't want to rollback the indexation
            // command because the indexer will process the command anyway. The worse case, the user
            // should request a subsequent indexation command and the indexer will manage the colision.
            item.IsPublished = false;
            CanWriteUserProfile(new LogTracer(), userId, profile, eTag);

            return Ok();
        }
    }
}
