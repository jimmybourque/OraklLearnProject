using JbtiEvolution.OraklLearn.Generator.Properties;
using JbtiEvolution.OraklLearn.Inference;
using JbtiEvolution.OraklLearn.OpenAI.Models;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using System.Reflection;
using System.Text;

namespace JbtiEvolution.OraklLearn.Generator.Books
{
    public class TextExpander
    {
        private readonly ITracable _tracer;
        private readonly IInferenceScopes _inference;
        private readonly string _language;
        private readonly SystemSettings _systemSettings;
        private readonly CancellationToken _cancellationToken;

        public string ExpandedText { get; set; } = string.Empty;

        public string? BookTitle { get; set; }
        public string? SectionTitle { get; set; }
        public string? ChapterTitle { get; set; }

        public TextExpander(SystemSettings systemSettings, ITracable tracer, IInferenceScopes inference,
            string language, CancellationToken cancellationToken)
        {
            _systemSettings = systemSettings ?? throw new ArgumentNullException(nameof(systemSettings));
            _tracer = tracer ?? throw new ArgumentNullException(nameof(tracer));
            _inference = inference ?? throw new ArgumentNullException(nameof(inference));
            _language = language ?? throw new ArgumentNullException(nameof(language));
            _cancellationToken = cancellationToken;
        }

        public bool Expand(string text, TextExpansionLevel level, TextLayout layout)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.TextExpanderMissingText, SystemCodesMessages.TextExpanderMissingText);
                return false;
            }

            try
            {
                var maxWords = level switch
                {
                    TextExpansionLevel.Short => 350,
                    TextExpansionLevel.Moderate => 700,
                    TextExpansionLevel.Long => 1000,
                    _ => 350,
                };

                bool complexLayout = layout == TextLayout.Complex;

                var prompts = PromptBuilder.TextExpansion(text, maxWords, _language, GetDataScopes(), complexLayout);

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

                ExpandedText = content!.ExtractFromMarkdownTag("markdown");

                if (ExpandedText == null || ExpandedText.Length == 0)
                {
                    _tracer.TraceEvent(Severity.Error, SystemCodes.TextExpanderMissingMarkdownTag,
                        SystemCodesMessages.MissingMarkdownTag);
                    return false;
                }

                _tracer.TraceEvent(Severity.Information, SystemCodes.TextExpanderExpandingSucceeded,
                    SystemCodesMessages.TextExpanderExpandingSucceeded);

                return true;
            }
            catch (Exception ex)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.TextExpanderExpandException, ex.Message);
                return false;
            }
        }


        /// <summary>
        /// Data scopes are optional, but if they are provided, they will be included in the prompt.
        /// </summary>
        private string GetDataScopes()
        {
            if (string.IsNullOrWhiteSpace(BookTitle) &&
                string.IsNullOrWhiteSpace(SectionTitle) &&
                string.IsNullOrWhiteSpace(ChapterTitle))
            {
                return string.Empty;
            }

            StringBuilder sb = new();

            sb.AppendLine($"- {Templates.TextExpanderDataScopeText}");

            if (BookTitle != null)
                sb.AppendLine($"  a) {Templates.TextExpanderBookTitle}: {BookTitle}");

            if (SectionTitle != null)
                sb.AppendLine($"  b) {SectionTitle}");

            if (ChapterTitle != null)
                sb.AppendLine($"  c) {ChapterTitle}");

            return sb.ToString();
        }
    }
}
