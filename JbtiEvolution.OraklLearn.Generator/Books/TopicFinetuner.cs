using JbtiEvolution.OraklLearn.Generator.Financial;
using JbtiEvolution.OraklLearn.Inference;
using JbtiEvolution.OraklLearn.OpenAI.Models;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Storing;
using JbtiEvolution.OraklLearn.Types.Tracing;
using JbtiEvolution.OraklLearn.Types.Transactions;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace JbtiEvolution.OraklLearn.Generator.Books
{
    public class TopicFinetuner
    {
        private readonly ITracable _tracer;
        private readonly IInferenceScopes _inference;
        private readonly SimpleCostCalculator _calculator;
        private readonly CancellationToken _cancellationToken;

        public States State { get; private set; } = States.Pending;

        public TopicFinetuner(ITracable tracer, IStorage profileStorage, IInferenceScopes inference, string username,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(tracer);
            ArgumentNullException.ThrowIfNull(inference);
            ArgumentNullException.ThrowIfNull(profileStorage);
            ArgumentNullException.ThrowIfNull(cancellationToken);

            if (string.IsNullOrEmpty(username))
                throw new ArgumentNullException(nameof(username));

            _tracer = tracer;
            _cancellationToken = cancellationToken;

            _inference = inference;
            inference.TraceModels();

            _calculator = new SimpleCostCalculator(_tracer, profileStorage, username);
        }

        public bool FinetunePrompt(FinetunePromptTransaction transaction, out string[] prompts)
        {
            prompts = [];

            // Indicates the name of the cost to use
            var fakeProfile = new CostingProfile();
            _calculator.CostName = nameof(fakeProfile.Finetune);
            _calculator.Cost = transaction.PresentedCost;

            if (!_calculator.CanPreauthorized(transaction.Id) ||
                !IsSubjectPoliciesCompliance(transaction.Settings!.Subject) ||
                !CanOptimize(transaction.Settings.Subject, transaction.Settings.Keywords, out string[] newPrompts) ||
                !_calculator.CanClaim(transaction.Id, GetType()))
                return false;

            prompts = newPrompts;
            return true;
        }

        private bool CanOptimize(string subject, string keywords, out string[] prompts)
        {
            prompts = [];

            _tracer.TraceEvent(Severity.Information, SystemCodes.FinetuningPrompt,
                SystemCodesMessages.FinetuningPrompt);

            var userPrompts = PromptBuilder.FinetuneSubject(BookSettings.GetFormattedSubject(subject, keywords), 100);

            RequestChat requestAi = new(_inference.Finetune.Model, userPrompts)
            {
                Temperature = 0.5F,
                TopP = 0.5F,
                MaxTokens = 2000,
                OutputFormat = LlmOutputFormat.Json
            };

            string methodName = MethodBase.GetCurrentMethod()?.Name ?? "CanOptimize";

            (string? response, var _) = _inference.Finetune
                .CompleteChat(requestAi, methodName, _cancellationToken).GetAwaiter().GetResult();

            if (response == null)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.FinetunePolicyViolationMissingJson1,
                    SystemCodesMessages.PolicyViolationMissingJson);
                return false;
            }

            // Do not extract a JSON fragment from a response that may contain injected instructions or prose.
            // The complete payload must match the finetuning contract and every prompt must contain text.
            if (!LlmOutputGuard.TryParseStrictJson<ResponseFinetune>(response, out ResponseFinetune? data) ||
                data?.Prompts is not { Length: > 0 } ||
                data.Prompts.Any(prompt => string.IsNullOrWhiteSpace(prompt)))
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.FinetunePolicyViolationBadJson2,
                    SystemCodesMessages.PolicyViolationBadJson);
                return false;
            }

            prompts = data.Prompts;
            return true;
        }

        /// <summary>
        /// Validate with OpenAI's moderation service to detect if the topic proposed by
        /// the user goes against content policies.
        /// </summary>
        protected bool IsSubjectPoliciesCompliance(string subject)
        {
            _tracer.TraceEvent(Severity.Information, SystemCodes.SubjectContentPolicyCheck,
                SystemCodesMessages.SubjectContentPolicyCheck);

            string methodName = MethodBase.GetCurrentMethod()?.Name ?? "IsSubjectPoliciesCompliance";

            ResponseModeration response = _inference.Moderation.ModerateContent(
                new RequestModeration(subject), methodName, _cancellationToken).Result;

            if (response?.Results?.Where(r => r.Flagged).ToList().Count > 0)
            {
                StringBuilder sb = new(SystemCodesMessages.PolicyContentViolation + " ");

                response!.Results!.Where(r => r.Flagged).ToList().ForEach(r => sb.AppendLine(r.ToString()));

                _tracer.TraceEvent(Severity.Error, SystemCodes.SubjectContentPolicyViolation, sb.ToString());
                return false;
            }

            return true;
        }
    }
}
