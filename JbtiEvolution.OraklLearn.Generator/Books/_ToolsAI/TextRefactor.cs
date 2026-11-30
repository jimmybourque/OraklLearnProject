using JbtiEvolution.OraklLearn.Inference;
using JbtiEvolution.OraklLearn.OpenAI.Models;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using System.Reflection;

namespace JbtiEvolution.OraklLearn.Generator.Books
{
    public class TextRefactor
    {
        private readonly ITracable _tracer;
        private readonly IInferenceScopes _inference;
        private readonly string _language;
        private readonly SystemSettings _systemSettings;
        private readonly CancellationToken _cancellationToken;

        public string StructuredText { get; set; } = string.Empty;

        public TextRefactor(SystemSettings systemSettings, ITracable tracer, IInferenceScopes inference,
            string language, CancellationToken cancellationToken)
        {
            _systemSettings = systemSettings ?? throw new ArgumentNullException(nameof(systemSettings));
            _tracer = tracer ?? throw new ArgumentNullException(nameof(tracer));
            _inference = inference ?? throw new ArgumentNullException(nameof(inference));
            _language = language ?? throw new ArgumentNullException(nameof(language));
            _cancellationToken = cancellationToken;
        }

        public bool Refactor(string text, TextLayout layout)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.TextRefactorMissingText, SystemCodesMessages.TextRefactorMissingText);
                return false;
            }

            try
            {
                var prompts = PromptBuilder.TextRefactor(text, _language, layout);

                RequestChat request = new(_inference.DefaultChat.Model, prompts)
                {
                    MaxTokens = _systemSettings.DefaultMaxTokens,
                    Temperature = 0.3F,
                    TopP = 0.3F,
                    FrequencyPenalty = 0.0F,
                    PresencePenalty = 0.0F
                };

                (var content, IncomeUsage? usage) = _inference.DefaultChat
                    .CompleteChat(request, MethodBase.GetCurrentMethod()!.Name, _cancellationToken).GetAwaiter().GetResult();

                if (content == null)
                    return false;

                StructuredText = content!.ExtractFromMarkdownTag("markdown");

                if (StructuredText == null || StructuredText.Length == 0)
                {
                    _tracer.TraceEvent(Severity.Error, SystemCodes.TextRefactorMissingMarkdownTag,
                        SystemCodesMessages.MissingMarkdownTag);
                    return false;
                }

                _tracer.TraceEvent(Severity.Information, SystemCodes.TextRefactorRefactoredSucceeded,
                    SystemCodesMessages.TextRefactorRefactoredSucceeded);

                return true;
            }
            catch (Exception ex)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.TextRefactorRefactorException, ex.Message);
                return false;
            }
        }
    }
}
