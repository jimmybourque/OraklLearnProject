using JbtiEvolution.OraklLearn.Inference;
using JbtiEvolution.OraklLearn.OpenAI.Models;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using JbtiEvolution.OraklLearn.Types.Transactions;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace JbtiEvolution.OraklLearn.Generator.Books
{
    public class TextReviewer
    {
        private readonly ITracable _tracer;
        private readonly IInferenceScopes _inference;
        private readonly CancellationToken _cancellationToken;

        public States State { get; private set; } = States.Pending;

        public TextReviewer(ITracable tracer, IInferenceScopes inference, string username,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(tracer);
            ArgumentNullException.ThrowIfNull(inference);
            ArgumentNullException.ThrowIfNull(cancellationToken);

            if (string.IsNullOrEmpty(username))
                throw new ArgumentNullException(nameof(username));

            _tracer = tracer;

            _inference = inference;
            inference.TraceModels();

            _cancellationToken = cancellationToken;
        }

        /// <summary>
        /// Checks the spelling of the specified text transaction and returns the detected spelling items.
        /// </summary>
        public bool SpellingCheck(SpellingCheckMdTransaction transation, out SpellingCheckMdItem[]? spellingItems)
        {
            spellingItems = null;

            if (!IsTextPoliciesCompliance(transation.Text) ||
                !CanSpellingCheck(transation.Text, out spellingItems))
                return false;

            return true;
        }


        /// <summary>
        /// Calls AI to detect grammar issues by splitting the text per line and analyzing each line.
        /// </summary>
        private bool CanSpellingCheck(string text, out SpellingCheckMdItem[]? spellingItems)
        {
            List<SpellingCheckMdItem> items = [];
            string[] lines = text.Split([".", Environment.NewLine], StringSplitOptions.RemoveEmptyEntries);

            Parallel.For(0, lines.Length, i =>
            {
                if (!string.IsNullOrWhiteSpace(lines[i]))
                {
                    var found = CorrectText(lines[i], i + 1);

                    if (found != null && found.Length > 0)
                        items.AddRange(found);
                }
            });

            spellingItems = [.. items];
            return !_tracer.HasError;
        }


        /// <summary>
        /// Call AI to detect any grammar issue.
        /// </summary>
        private SpellingCheckMdItem[] CorrectText(string text, int index)
        {
            _tracer.TraceEvent(Severity.Information, SystemCodes.SpellingCheckPrompt,
                $"[L{index}] " + SystemCodesMessages.SpellingCheckPrompt);

            var userPrompts = PromptBuilder.SpellingTextMD(text);

            RequestChat requestAi = new(_inference.SpellingCheck.Model, userPrompts)
            {
                Temperature = 0.5F,
                TopP = 0.5F,
                MaxTokens = 8000,
                PresencePenalty = 0F,
                FrequencyPenalty = 0F
            };

            string methodName = MethodBase.GetCurrentMethod()?.Name ?? "CanSpellingCheck";

            (string? response, var _) = _inference.SpellingCheck
                .CompleteChat(requestAi, methodName, _cancellationToken).GetAwaiter().GetResult();

            if (response == null)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.SpellingCheckMissingResponse,
                    $"[L{index}] " + SystemCodesMessages.SpellingCheckMissingResponse);
                return null;
            }

            if (response == "[none]")
                return [];

            var errors = ParseItems(response);

            if (errors.Length > 0)
                _tracer.TraceEvent(Severity.Information, SystemCodes.SpellingCheckIssuesFound,
                    $"[L{index}] " + string.Format(SystemCodesMessages.SpellingCheckIssuesFound, errors.Length));

            return errors;
        }


        /// <summary>
        /// Extract the values from the inifile structure.
        /// </summary>
        private static SpellingCheckMdItem[] ParseItems(string ini)
        {
            var items = new List<SpellingCheckMdItem>();

            // Split sections by "[correction]"
            // Assuming each [correction] is a section start
            string[] sections = ini.Split(new[] { "[correction]" }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var section in sections)
            {
                var item = new SpellingCheckMdItem();

                // Use Regex to find keys and values line by line
                var lines = section.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

                var replacementsList = new List<string>();

                foreach (var line in lines)
                {
                    var match = Regex.Match(line, @"^(?<key>[^=]+)=(?<value>.+)$");
                    if (!match.Success) continue;

                    string key = match.Groups["key"].Value.Trim();
                    string value = match.Groups["value"].Value.Trim();

                    switch (key)
                    {
                        case "message":
                            item.Message = value;
                            break;
                        case "entire_phrase":
                            item.EntirePhrase = value;
                            break;
                        case "original":
                            item.Original = value;
                            break;
                        default:
                            // Check if key starts with "replacements_"
                            if (key.StartsWith("replacements_", StringComparison.OrdinalIgnoreCase))
                            {
                                replacementsList.Add(value);
                            }
                            break;
                    }
                }

                item.Replacements = [.. replacementsList];

                if (!string.IsNullOrWhiteSpace(item.EntirePhrase) && !string.IsNullOrWhiteSpace(item.Message)
                    && !string.IsNullOrWhiteSpace(item.Original) && item.Replacements.Length > 0)
                {
                    items.Add(item);
                }
            }

            return items.ToArray();
        }


        /// <summary>
        /// Validate with OpenAI's moderation service to detect if the text proposed by
        /// the user goes against content policies.
        /// </summary>
        protected bool IsTextPoliciesCompliance(string text)
        {
            _tracer.TraceEvent(Severity.Information, SystemCodes.TextContentPolicyCheck,
                SystemCodesMessages.TextContentPolicyCheck);

            string methodName = MethodBase.GetCurrentMethod()?.Name ?? "IsTextPoliciesCompliance";

            ResponseModeration response = _inference.Moderation.ModerateContent(
                new RequestModeration(text), methodName, _cancellationToken).Result;

            if (response?.Results?.Where(r => r.Flagged).ToList().Count > 0)
            {
                StringBuilder sb = new(SystemCodesMessages.PolicyContentViolation + " ");

                response!.Results!.Where(r => r.Flagged).ToList().ForEach(r => sb.AppendLine(r.ToString()));

                _tracer.TraceEvent(Severity.Error, SystemCodes.TextContentPolicyViolation, sb.ToString());
                return false;
            }

            return true;
        }
    }
}
