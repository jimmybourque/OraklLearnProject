using JbtiEvolution.BnonAI.API;
using JbtiEvolution.OraklLearn.API.Models;
using JbtiEvolution.OraklLearn.API.SwaggerExamples;
using JbtiEvolution.OraklLearn.Connectors.AzureBlob;
using JbtiEvolution.OraklLearn.Instance.Core.Mutex;
using JbtiEvolution.OraklLearn.RevisionProject.Core.Reviewing;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Swashbuckle.AspNetCore.Annotations;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.API.Controllers
{
    [SwaggerTag(description: "The API provides endpoints for managing revision projects and practice sessions. Users can create, delete, and manage projects, initiate and terminate practice sessions, and submit answers for questions within a session.")]
    [Authorize]
    [ApiController]
    [Route("[controller]")]
    public class RevisionProjectController : ControllerBase
    {
        private readonly AzBlobStorage _projectStorage;
        private readonly AzBlobStorage _catalogStorage;
        private readonly ExamManagerSettings _examSettings;
        private readonly RevisionSettings _revisionSettings;

        public RevisionProjectController(
            IOptions<OpenIdSettings> openIdSettings,
            IOptions<StorageSettings> storageSettings,
            IOptions<ApiSettingsDto> apiSettings,
            IOptions<ServiceBusDto> serviceBusSettings,
            IOptions<RevisionSettings> revisionSettings,
            IOptions<ExamManagerSettings> settings)
            : base(openIdSettings, apiSettings, storageSettings, serviceBusSettings)
        {
            _projectStorage = new(new(storageSettings.Value.AccountName,
                storageSettings.Value.RevisionProjectContainer, storageSettings.Value.AccountKey));

            _catalogStorage = new(new(storageSettings.Value.AccountName,
               storageSettings.Value.CatalogContainer, storageSettings.Value.AccountKey));

            _examSettings = settings.Value;
            _revisionSettings = revisionSettings.Value;
        }


        [HttpGet("projects")]
        [SwaggerOperation("Get the collection of revision projects from the user profile.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language contains an invalid value or an issue occurs.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled.")]
        [SwaggerResponse(HttpCodes.OK, "The user's collection of revision projects.", typeof(RevisionProjectCollectionDto))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(RevisionProjectCollectionDtoExample))]
        [Produces("application/json")]
        public IActionResult GetProjects(

            [SwaggerParameter(Required =true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out UserProfile? profile, out _)) return responsePr;

            if (GetManager(profile!).GetProjects(out RevisionProjectCollection? collection, out ValidationMessage? error))
            {
                collection!.Items?
                    .ForEach(item => item.Sessions?
                    .ForEach(session => session.QuestionsBlock = null));

                return Ok(RevisionProjectCollectionDto.Clone(collection));
            }

            return new BadRequestObjectResult(
                new ResultMessageDto() { Code = error!.Code, Message = error.Message! });
        }


        [RequiredUnlockedDataMutex(ObjectExtensions.Mutex_DataIntegrity)]
        [HttpPost()]
        [SwaggerOperation("The user creates a new project with selected exams.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language or the request contains invalid values, or an issue occurs.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled or the user does not have access to the specified exam in the request.")]
        [SwaggerResponse(HttpCodes.OK, "The create revision project.", typeof(CreateRevisionProjectResponse))]
        [SwaggerRequestExample(typeof(CreateRevisionProjectRequest), typeof(CreateRevisionProjectRequestExample))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(CreateRevisionProjectResponseExample))]
        [Produces("application/json")]
        public IActionResult CreateProject(
            [SwaggerParameter(Required =true)]
            [FromBody]
            CreateRevisionProjectRequest request,

            [SwaggerParameter(Required =true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out UserProfile? profile, out _)) return responsePr;

            if (GetManager(profile!).CanCreateProject(request.Name, request.EffortLevel, request.Eids,
                out Guid? projectId, out ValidationMessage? error))
            {
                return new OkObjectResult(
                    new CreateRevisionProjectResponse() { ProjectId = (Guid)projectId! });
            }

            return new BadRequestObjectResult(
                new ResultMessageDto() { Code = error!.Code, Message = error.Message! });
        }


        [HttpDelete("{projectId}")]
        [SwaggerOperation("Delete an existing project for the user.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language contains an invalid value or an issue occurs.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled or the user does not have access to the specified project ID.")]
        [SwaggerResponse(HttpCodes.OK, "The project has been deleted successfully.")]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [Produces("application/json")]
        public IActionResult DeleteProject(
            [SwaggerParameter(Required =true)]
            [FromRoute]
            Guid projectId,

            [SwaggerParameter(Required =true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out UserProfile? profile, out _)) return responsePr;

            if (GetManager(profile!).DeleteProject(projectId, out ValidationMessage? error))
                return Ok();

            return new BadRequestObjectResult(
                new ResultMessageDto() { Code = error!.Code, Message = error.Message! });
        }


        [HttpGet("{projectId}/summary")]
        [SwaggerOperation("Returns detailed recommendations for chapters to review, as well as the list of mastered chapters and sections.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language contains an invalid value or an issue occurs.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled or the user does not have access to the specified project ID.")]
        [SwaggerResponse(HttpCodes.OK, "Returns detailed recommendations for chapters to review.", typeof(ReviewingPlanDto))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(ReviewingPlanDtoExample))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [Produces("application/json")]
        public IActionResult SummarizeReviewing(
            [SwaggerParameter(Required =true)]
            [FromRoute]
            Guid projectId,

            [SwaggerParameter(Required =true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out UserProfile? profile, out _)) return responsePr;

            if (GetManager(profile!).CanSummarizeReviewing(projectId, out ReviewingPlan? plan, out ValidationMessage? error))
                return Ok(ReviewingPlanDto.Clone(plan!));

            return new BadRequestObjectResult(
                new ResultMessageDto() { Code = error!.Code, Message = error.Message! });
        }


        [HttpPost("{projectId}/session")]
        [SwaggerOperation("Create a new session for the specified revision project.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language contains an invalid value or an issue occurs.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled or the user does not have access to the specified project ID.")]
        [SwaggerResponse(HttpCodes.OK, "The state of the new project session.", typeof(RevisionSessionDto))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(RevisionSessionDtoExample))]
        [Produces("application/json")]
        public IActionResult StartSession(
            [SwaggerParameter(Required =true)]
            [FromRoute]
            Guid projectId,

            [SwaggerParameter(Required =true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out UserProfile? profile, out _)) return responsePr;

            if (GetManager(profile!).CanStartSession(projectId, out RevisionSession? session, out ValidationMessage? error))
            {
                var result = RevisionSessionDto.Clone(session!);
                result.QuestionsBlock = null;
                return Ok(result);
            }

            return new BadRequestObjectResult(
                new ResultMessageDto() { Code = error!.Code, Message = error.Message! });
        }


        [HttpDelete("{projectId}/session/{sessionId}")]
        [SwaggerOperation("Terminate the active practice session for the user.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language contains an invalid value or an issue occurs.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled, the user does not have access to the specified project ID.")]
        [SwaggerResponse(HttpCodes.OK, "The session is terminated and archived in the revision project. The result is then calculated and returned to the user.", typeof(RevisionSessionDto))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(DeleteRevisionSessionDtoExample))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [Produces("application/json")]
        public IActionResult TerminateSession(
            [SwaggerParameter(Required =true)]
            [FromRoute]
            Guid projectId,

            [SwaggerParameter(Required =true)]
            [FromRoute]
            Guid sessionId,

            [SwaggerParameter(Required =true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out UserProfile? profile, out _)) return responsePr;

            if (GetManager(profile!).CanTerminateSession(projectId, sessionId,
                out RevisionSession? session, out ValidationMessage? error))
                return new OkObjectResult(RevisionSessionDto.Clone(session!));

            return new BadRequestObjectResult(
                new ResultMessageDto() { Code = error!.Code, Message = error.Message! });
        }


        [HttpGet("{projectId}/session/{sessionId}")]
        [SwaggerOperation("Get the active practice session for the specified project and user.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language contains an invalid value or an issue occurs.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled or the user does not have access to the specified project ID.")]
        [SwaggerResponse(HttpCodes.OK, "The state of the project session.", typeof(RevisionSessionDto))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(RevisionSessionDtoExample))]
        [Produces("application/json")]
        public IActionResult GetSession(
            [SwaggerParameter(Required =true)]
            [FromRoute]
            Guid projectId,

            [SwaggerParameter(Required =true)]
            [FromRoute]
            Guid sessionId,

            [SwaggerParameter(Required =true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out UserProfile? profile, out _)) return responsePr;

            if (GetManager(profile!).CanGetActiveSession(projectId, sessionId, out RevisionSession? session, out ValidationMessage? error))
                return Ok(RevisionSessionDto.Clone(session!));

            return new BadRequestObjectResult(
                new ResultMessageDto() { Code = error!.Code, Message = error.Message! });
        }


        [HttpPost("{projectId}/session/{sessionId}/questionsanswers")]
        [SwaggerOperation("Answered questions are submitted, and new questions are returned while the training duration has not ended.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language contains an invalid value, or an issue occurs with the answers or processing.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled or the user does not have access to the specified project ID.")]
        [SwaggerResponse(HttpCodes.OK, "New questions are returned while the training duration has not ended. IsCompleted is true if the training duration has ended.", typeof(RevisionProjectQuestionsBlockDto))]
        [SwaggerRequestExample(typeof(RevisionProjectAnswersBlockDto), typeof(RevisionProjectQuestionAnswersBlockDtoExample))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(RevisionProjectQuestionsBlockDtoExample))]
        [Produces("application/json")]
        public IActionResult ProcessQuestionAnswers(
            [SwaggerParameter(Required =true)]
            [FromRoute]
            Guid projectId,

            [SwaggerParameter(Required =true)]
            [FromRoute]
            Guid sessionId,

            [SwaggerParameter(Required =true)]
            [FromHeader]
            string language,

            [SwaggerParameter(Required =true)]
            [FromBody]
            RevisionProjectAnswersBlockDto answers)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out UserProfile? profile, out _)) return responsePr;

            var manager = GetManager(profile!);

            // Save the answers and return new questions
            if (manager.CanProcessAnswerCycle(projectId, sessionId, answers.CloneFrom(),
                out RevisionProjectQuestionsBlock? questions, out ValidationMessage? error))
                return Ok(RevisionProjectQuestionsBlockDto.Clone(questions!));

            return new BadRequestObjectResult(
                new ResultMessageDto() { Code = error!.Code, Message = error.Message! });
        }


        [HttpPost("{projectId}/session/{sessionId}/answers")]
        [SwaggerOperation("Answered questions have been submitted by the revision site.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language contains an invalid value, or an issue occurs with the answers or processing.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled or the user does not have access to the specified project ID.")]
        [SwaggerResponse(HttpCodes.OK, "Answers have been saved.")]
        [SwaggerRequestExample(typeof(RevisionProjectAnswersBlockDto), typeof(RevisionProjectAnswersBlockDtoExample))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [Produces("application/json")]
        public IActionResult ProcessAnswers(
            [SwaggerParameter(Required =true)]
            [FromRoute]
            Guid projectId,

            [SwaggerParameter(Required =true)]
            [FromRoute]
            Guid sessionId,

            [SwaggerParameter(Required =true)]
            [FromHeader]
            string language,

            [SwaggerParameter(Required =true)]
            [FromBody]
            RevisionProjectAnswersBlockDto answers)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out UserProfile? profile, out _)) return responsePr;


            // Only answers are authorized
            if (answers.NoAnsweredIndex?.Count > 0)
                return new BadRequestObjectResult(new ValidationMessage(
                    ApiCodes.RevisionProjectNotAllowedNoAnswered,
                    string.Format(Properties.Resources.RevisionProjectNotAllowedNoAnswered, $"{nameof(answers)}.{nameof(answers.NoAnsweredIndex)}")));

            if (!(answers.Answers?.Count > 0))
                return new BadRequestObjectResult(new ValidationMessage(
                    ApiCodes.RevisionProjectMissingAnswers,
                    string.Format(Properties.Resources.RevisionProjectMissingAnswers, $"{nameof(answers)}.{nameof(answers.Answers)}")));

            if (answers.Answers.Any(ans => ans.ScoreLevel == null))
                return new BadRequestObjectResult(new ValidationMessage(
                    ApiCodes.MissingScoreLevelValue, Properties.Resources.MissingScoreLevelValue));


            var manager = GetManager(profile!);

            if (manager.CanProcessAnswerCycle(projectId, sessionId, answers.CloneFrom(),
                    out ValidationMessage? error))
                return Ok();

            return new BadRequestObjectResult(
                new ResultMessageDto() { Code = error!.Code, Message = error.Message! });
        }


        private RevisionProjectManager GetManager(UserProfile profile)
        {
            return new RevisionProjectManager(_projectStorage, _catalogStorage,
                profile, _examSettings, _revisionSettings, ProfileStorage);
        }
    }
}
