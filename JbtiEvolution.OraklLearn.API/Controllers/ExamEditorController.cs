using JbtiEvolution.BnonAI.API;
using JbtiEvolution.OraklLearn.API.Models;
using JbtiEvolution.OraklLearn.API.Services;
using JbtiEvolution.OraklLearn.API.SwaggerExamples;
using JbtiEvolution.OraklLearn.Connectors.AzureBlob;
using JbtiEvolution.OraklLearn.Core;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Messaging;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using JbtiEvolution.OraklLearn.Types.Transactions;
using JbtiEvolution.OraklLearn.Types.Validading;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Swashbuckle.AspNetCore.Annotations;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.API.Controllers
{
    [SwaggerTag(description: "The ExamEditor API allows users to manage, edit, and persist exam data, with caching to prevent data loss. It also supports a review workflow for text validation and tracking progress. Go to namespace JbtiEvolution.OraklLearn.Types.Validading to read Question Schemas.")]
    [Authorize]
    [ApiController]
    [Route("[controller]")]
    public class ExamEditorController(
        IOptions<OpenIdSettings> openIdSettings,
        IOptions<ApiSettingsDto> apiSettings,
        IOptions<StorageSettings> storageSettings,
        IOptions<ServiceBusDto> serviceBusSettings)
        : ControllerBase(openIdSettings, apiSettings, storageSettings, serviceBusSettings)
    {
        private readonly AzBlobStorage _catalogStorage = new(new(storageSettings.Value.AccountName,
            storageSettings.Value.CatalogContainer, storageSettings.Value.AccountKey));

        private readonly AzBlobStorage _cachingStorage = new(new(storageSettings.Value.AccountName,
            storageSettings.Value.ExamEditorCachingContainer, storageSettings.Value.AccountKey));


        [HttpGet("exams")]
        [SwaggerOperation("Return the user's collection of exams.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language contains and invalid value.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled.")]
        [SwaggerResponse(HttpCodes.OK, "The information about the collection of exams.", typeof(CollectionResponse))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(ExamCollectionResponseExample))]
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

        [HttpGet("exam/{eid}")]
        [SwaggerOperation("Get the exam definition associated with the related BID.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language or the EID contain and invalid value.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user's account is disabled or does not have access to the exam.")]
        [SwaggerResponse(HttpCodes.OK, "The definition of the exam. Go to namespace JbtiEvolution.OraklLearn.Types.Validading to read Question Schemas.", typeof(ExamEditorResponse))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(ExamEditorResponseExample))]
        [Produces("application/json")]
        public IActionResult GetExam(
            [SwaggerParameter(Required =true)]
            [FromRoute]
            Guid eid,

            [SwaggerParameter(Required =true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out UserProfile? userProfile, out _)) return responsePr;
            if (!IsAuthorizedExamAccess(eid, userId, userProfile!, out IActionResult? responseAu)) return responseAu;
            if (!CanReadExam(eid, out Exam? exam, _catalogStorage, out IActionResult? responseEx)) return responseEx;

            ExamEditorResponse response = new()
            {
                Eid = exam!.Eid,
                Bid = exam.Bid,
                Date = exam.Date.GetValueOrDefault(),
                Scores = exam.Scores,
                Title = exam.Title,
                Questions = exam.Questions,
                CountdownMinutes = exam.CountdownMinutes,
                CountdownOption = exam.CountdownOption,
                UserId = userId,
                Version = exam.Version,
                Language = exam.Language
            };

            return new OkObjectResult(response);
        }

        /// <param name="request">The new exam definition.</param>
        [HttpPost("exam")]
        [SwaggerOperation("The user saves the exam modification.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language or settings contain invalid values.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user's account is disabled or does not have access to the exam.")]
        [SwaggerResponse(HttpCodes.OK, "The exam has been successfully saved.")]
        [SwaggerRequestExample(typeof(ExamEditorRequest), typeof(ExamEditorRequestExample))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [Produces("application/json")]
        public IActionResult Post(
            [SwaggerParameter(Required = true)]
            [FromBody]
            ExamEditorRequest request,

            [SwaggerParameter(Required = true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out UserProfile? userProfile, out _)) return responsePr;
            if (!IsAuthorizedExamAccess(request.Eid, userId, userProfile!, out IActionResult? responseAu)) return responseAu;
            if (!CanReadExam(request.Eid, out Exam? exam, _catalogStorage, out IActionResult? responseEx)) return responseEx;


            List<ValidationError> errors = ValidQuestions(request?.Questions);

            ExamSettings settings = new()
            {
                Bid = request!.Bid,
                Language = language,
                Countdown = request.CountdownMinutes,
                CountdownOption = request.CountdownOption,
                ChoicesWeighting = request.Scores?.Choices ?? 0,
                SelectWeighting = request.Scores?.Select ?? 0,
                FindErrorWeighting = request.Scores?.FindError ?? 0,
                FlowWeighting = request.Scores?.Flow ?? 0,
                IntruderWeighting = request.Scores?.Intruder ?? 0,
                LineLinkWeighting = request.Scores?.LineLink ?? 0,
                MatrixCategoryWeighting = request.Scores?.MatrixCategory ?? 0,
                ScrambledWeighting = request.Scores?.Scrambled ?? 0,
                TextWeighting = request.Scores?.Text ?? 0,
                WordBoxWeighting = request.Scores?.WordBox ?? 0,
                YesNoWeighting = request.Scores?.YesNo ?? 0
            };

            settings.Valid(true).ToList().ForEach(msg => errors.Add(
                new ValidationError() { Message = msg.Message!, IsFatal = true }));

            if (request.Version != exam!.Version)
                errors.Add(new ValidationError() { Message = Properties.Resources.ExamDataVersionDoNotMatch, IsFatal = true });

            if (errors.Count == 0)
            {
                bool wasPublished = userProfile!.Collection
                    .FirstOrDefault(item => item.Kind == ContentKinds.Exam && item.Bid == exam!.Eid)?
                    .IsPublished == true;

                if (!new ContentRevisionStore(_catalogStorage).TryCreate(
                    "exam",
                    exam.Eid,
                    exam.Version,
                    exam.Title ?? string.Empty,
                    userId!,
                    wasPublished,
                    ContentRevisionReason.Save,
                    null,
                    exam))
                    return StatusCode(StatusCodes.Status503ServiceUnavailable);

                exam!.Questions = request!.Questions;
                exam.CountdownOption = request.CountdownOption;
                exam.CountdownMinutes = request.CountdownMinutes;
                exam.Scores = request.Scores;
                exam.Version = exam.Version + 1;

                if (!TryWriteExam(exam))
                    return StatusCode(StatusCodes.Status503ServiceUnavailable, 
                        new ResultMessageDto(ApiCodes.ExamSaveCacheFailed, Properties.Resources.ExamSaveCacheFailed));

                return Ok();
            }

            return new BadRequestObjectResult(errors[0]);
        }


        /// <param name="request">The exam definition.</param>
        [HttpPost, Route("cache")]
        [SwaggerOperation("Persists the user-data from the exam editor into the profil storage. That prevents to lose a work in progress.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language or settings contain invalid values.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user's account is disabled.")]
        [SwaggerResponse(HttpCodes.OK, "The exam has been successfully cached.")]
        [SwaggerRequestExample(typeof(ExamEditorUserCacheDto), typeof(ExamEditorUserCacheExample))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [Produces("application/json")]
        public IActionResult SetCache(
            [SwaggerParameter(Required = true)]
            [FromBody]
            ExamEditorUserCacheDto request,

            [SwaggerParameter(Required = true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out _, out _)) return responsePr;

            string json = JsonTool.From(request);
            var tracer = new LogTracer();
            _cachingStorage.WriteJson(tracer, $"{userId}.usersession.json", json, overwrite: true);

            if (tracer.Logs.Any(l => l.Severity == Severity.Error))
            {
                Console.Error.WriteLine(JsonTool.From(tracer.Logs));

                return StatusCode(StatusCodes.Status503ServiceUnavailable,
                    new ResultMessageDto(ApiCodes.ExamCanWriteCacheFailed, Properties.Resources.ExamCanWriteCacheFailed));
            }

            return Ok();
        }


        [HttpGet, Route("cache")]
        [SwaggerOperation("Reads the persisted user-data for the exam editor from the profil storage.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language contains an invalid value.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user's account is disabled.")]
        [SwaggerResponse(HttpCodes.OK, "The exam definition retrieved from the cache.", typeof(ExamEditorUserCacheDto))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(ExamEditorUserCacheExample))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [Produces("application/json")]
        public IActionResult GetCache(
            [SwaggerParameter(Required = true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out _, out _)) return responsePr;

            var tracer = new LogTracer();
            string json = _cachingStorage.ReadJson(tracer, $"{userId}.usersession.json");

            if (json == null)
                return NotFound(); // No cached data

            if (tracer.Logs.Any(l => l.Code == AzBlobCodes.AzureBlobStorageReadException))
                return NotFound();

            if (tracer.Logs.Any(l => l.Severity == Severity.Error))
            {
                Console.Error.WriteLine(JsonTool.From(tracer.Logs));

                return StatusCode(StatusCodes.Status503ServiceUnavailable,
                   new ResultMessageDto(ApiCodes.ExamCanReadCacheFailed, Properties.Resources.ExamCanReadCacheFailed));
            }

            if (!TryDeserialize(json, out ExamEditorUserCacheDto? response))
                return InvalidStoredJsonDataResult();

            return Ok(response);
        }


        /// <param name="request">The list of questions containing text to be reviewed.</param>
        [HttpPost, Route("review")]
        [SwaggerOperation("Creates a request for a text-review transaction.",
            Tags = new[] { "review", "transaction", "ExamEditor" })]
        [SwaggerResponse(HttpCodes.BadRequest, "When either the language or the questions contain invalid values.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user's account is disabled.")]
        [SwaggerResponse(HttpCodes.OK, "The transaction ID of the task.", typeof(JobReferenceDto))]
        [SwaggerRequestExample(typeof(ExamEditorReviewRequest), typeof(ExamEditorReviewRequestExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(JobReferenceExample))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [Produces("application/json")]
        public async Task<IActionResult> PostReview(
            [SwaggerParameter(Required = true)]
            [FromBody]
            ExamEditorReviewRequest request,

            [SwaggerParameter(Required = true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out _, out _)) return responsePr;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;

            List<ValidationError> errors = ValidQuestions(request?.Questions);

            if (errors.Any(e => e.IsFatal))
                return new BadRequestObjectResult(errors[0]);

            ExamReviewTransaction transaction = new()
            {
                UserId = userId!,
                Language = request!.Language,
                Questions = request.Questions
            };

            return await PostTransactionAsync(transaction, new ExamReviewMessageV1());
        }


        [HttpGet, Route("review/state")]
        [SwaggerOperation("Get the status of the job waiting for completion on the service side.",
            Tags = new[] { "review", "state", "ExamEditor" })]
        [SwaggerResponse(HttpCodes.OK, "Retrieves details about the transaction process.", typeof(ExamReviewTransactionDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled or the transaction ID is not associated with the user.")]
        [SwaggerResponse(HttpCodes.NotFound, "When the transaction could not be found.")]
        [SwaggerResponseExample(HttpCodes.OK, typeof(ExamReviewTransactionDtoExample))]
        [Produces("application/json")]
        public IActionResult GetReview(
            [SwaggerParameter(Required =true)]
            [FromQuery]
            Guid t)
        {
            var transaction = TryGetStates<ExamReviewTransaction>(t, out IActionResult? result);

            if (transaction == null)
                return result!;

            return Ok(new ExamReviewTransactionDto(transaction));
        }


        /// <summary>
        /// Write the exam-data to the storage
        /// </summary>
        private bool TryWriteExam(Exam exam)
        {
            string json;

            try
            {
                json = JsonTool.From(exam);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(string.Format(Properties.Resources.FailedSerializeExam, ex.Message));
                return false;
            }

            try
            {
                LogTracer tracer = new();
                _catalogStorage.WriteJson(tracer, $"{exam.Eid.ToString().ToLower()}.{ObjectExtensions.ExamJson}", json, overwrite: true);

                // If occured, reports the first error
                if (tracer.Logs.Any(t => t.Severity == Severity.Error))
                {
                    Console.Error.WriteLine(JsonTool.From(tracer.Logs));
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(string.Format(Properties.Resources.FailedWriteExamToStorage, ex.Message));
                return false;
            }

            return true;
        }


        /// <summary>
        /// Validates each question for their content
        /// </summary>
        private static List<ValidationError> ValidQuestions(List<ExamQuestion>? questions)
        {
            List<ValidationError> errors = [];

            if (questions == null || questions.Count == 0)
            {
                errors.Add(new ValidationError()
                {
                    IsFatal = true,
                    Message = Properties.Resources.MissingQuestions
                });
                return errors;
            }

            questions.ForEach(question =>
            {
                IQuestionValidable validator = ValidatorFactory.GetInstance(question.KindEnum);
                bool result = validator.Validate(question);

                if (validator.Errors?.Where(e => e.IsFatal).Any() == true)
                    errors.Add(validator.Errors?.Where(e => e.IsFatal).First()!);
            });

            return errors;
        }
    }
}
