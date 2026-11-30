using JbtiEvolution.OraklLearn.Inference;
using JbtiEvolution.OraklLearn.OpenAI.Models;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using System.Reflection;

namespace JbtiEvolution.OraklLearn.Generator.Books
{
    public class ContentTuner
    {
        private readonly ITracable _tracer;
        private readonly IInferenceScopes _inference;
        private readonly SystemSettings _systemSettings;
        private readonly CancellationToken _cancellationToken;

        public List<string> History { get; set; } = [];
        public string TunedContent { get; set; } = string.Empty;

        public ContentTuner(SystemSettings systemSettings, ITracable tracer, IInferenceScopes inference,
            CancellationToken cancellationToken)
        {
            _systemSettings = systemSettings ?? throw new ArgumentNullException(nameof(systemSettings));
            _tracer = tracer ?? throw new ArgumentNullException(nameof(tracer));
            _inference = inference ?? throw new ArgumentNullException(nameof(inference));
            _cancellationToken = cancellationToken;
        }


        /// <summary>
        /// Tune the content based on the provided settings. 
        /// Each tuning option (language, tone, audience) can be applied independently.
        /// The method will return false if no content is provided or if no tuning options are enabled.
        /// </summary>
        public bool Tune(string content, ContentObjectiveSettings settings)
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                _tracer.TraceEvent(Severity.Error,
                    SystemCodes.ContentRefactorMissingText, SystemCodesMessages.TextRefactorMissingText);
                return false;
            }

            // Be sure that at least one tuning option is enabled
            _ = settings ?? throw new ArgumentNullException(nameof(settings));

            if (settings.Language == ContentTunerLanguage.None
                && settings.Tone == ContentTunerTone.None
                && settings.Audience == ContentTunerAudience.None
                && settings.WritingType == WritingType.None
                && settings.Culture == CultureType.None)
            {
                _tracer.TraceEvent(Severity.Error,
                    SystemCodes.ContentTunerMissingAtLeastOneOption, SystemCodesMessages.ContentTunerMissingAtLeastOneOption);
                return false;
            }

            _tracer.TraceEvent(Severity.Information, SystemCodes.ContentTunerOptions, settings.ToString());


            // Apply every enabled tuning option.
            string? result;

            if (settings.Tone != ContentTunerTone.None)
            {
                if (!TuneTone(content, settings.Tone, out result))
                    return false;

                content = result!;
            }

            if (settings.Audience != ContentTunerAudience.None)
            {
                if (!TuneAudience(content, settings.Audience, out result))
                    return false;

                content = result!;
            }

            if (settings.WritingType != WritingType.None)
            {
                if (!TuneWritingType(content, settings.WritingType, out result))
                    return false;

                content = result!;
            }

            if (settings.Culture != CultureType.None)
            {
                if (!TuneCulture(content, settings.Culture, out result))
                    return false;

                content = result!;
            }

            if (settings.Language != ContentTunerLanguage.None)
            {
                if (!TuneLanguage(content, settings.Language, out result))
                    return false;

                content = result!;
            }

            TunedContent = content;
            return true;
        }


        /// <summary>
        /// Apply tone tuning to the content.
        /// </summary>
        private bool TuneTone(string text, ContentTunerTone tone, out string? tunedContent)
        {
            _tracer.TraceEvent(Severity.Information, SystemCodes.TuningToTone, string.Format(SystemCodesMessages.TuningToTone, tone));
            tunedContent = null;

            try
            {
                var prompts = PromptBuilder.TuneTone(text, tone);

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

                string tunedText = content!.ExtractFromMarkdownTag("markdown");

                if (tunedText == null || tunedText.Length == 0)
                {
                    _tracer.TraceEvent(Severity.Error, SystemCodes.TuneToneMissingMarkdownTag,
                        SystemCodesMessages.MissingMarkdownTag);
                    return false;
                }

                _tracer.TraceEvent(Severity.Information, SystemCodes.TuneToneSucceeded,
                   string.Format(SystemCodesMessages.TuneToneSucceeded, tone));


                History.Add(tunedText);
                tunedContent = tunedText;
                return true;
            }
            catch (Exception ex)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.TuneToneException, ex.Message);
                return false;
            }
        }


        /// <summary>
        /// Apply audience tuning to the content.
        /// </summary>
        private bool TuneAudience(string text, ContentTunerAudience audience, out string? tunedContent)
        {
            _tracer.TraceEvent(Severity.Information, SystemCodes.TuningForAudience, string.Format(SystemCodesMessages.TuningForAudience, audience));
            tunedContent = null;

            try
            {
                var prompts = PromptBuilder.TuneAudience(text, audience);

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

                string tunedText = content!.ExtractFromMarkdownTag("markdown");

                if (tunedText == null || tunedText.Length == 0)
                {
                    _tracer.TraceEvent(Severity.Error, SystemCodes.TuneAudienceMissingMarkdownTag,
                        SystemCodesMessages.MissingMarkdownTag);
                    return false;
                }

                _tracer.TraceEvent(Severity.Information, SystemCodes.TuneAudienceSucceeded,
                   string.Format(SystemCodesMessages.TuneAudienceSucceeded, audience));


                History.Add(tunedText);
                tunedContent = tunedText;
                return true;
            }
            catch (Exception ex)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.TuneAudienceException, ex.Message);
                return false;
            }
        }


        /// <summary>
        /// Apply language tuning to the content.
        /// </summary>
        private bool TuneLanguage(string text, ContentTunerLanguage language, out string? tunedContent)
        {
            _tracer.TraceEvent(Severity.Information, SystemCodes.TuningLanguage, string.Format(SystemCodesMessages.TuningLanguage, language));
            tunedContent = null;

            try
            {
                var prompts = PromptBuilder.TuneLanguage(text, language);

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

                string tunedText = content!.ExtractFromMarkdownTag("markdown");

                if (tunedText == null || tunedText.Length == 0)
                {
                    _tracer.TraceEvent(Severity.Error, SystemCodes.TuneLanguageMissingMarkdownTag,
                        SystemCodesMessages.MissingMarkdownTag);
                    return false;
                }

                _tracer.TraceEvent(Severity.Information, SystemCodes.TuneLanguageSucceeded,
                   string.Format(SystemCodesMessages.TuneLanguageSucceeded, language));


                History.Add(tunedText);
                tunedContent = tunedText;
                return true;
            }
            catch (Exception ex)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.TuneLanguageException, ex.Message);
                return false;
            }
        }


        private bool TuneCulture(string text, CultureType culture, out string? tunedContent)
        {
            _tracer.TraceEvent(Severity.Information, SystemCodes.TuningCulture, string.Format(SystemCodesMessages.TuningCulture, culture));
            tunedContent = null;

            try
            {
                var prompts = PromptBuilder.TuneCulture(text, culture);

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

                string tunedText = content!.ExtractFromMarkdownTag("markdown");

                if (tunedText == null || tunedText.Length == 0)
                {
                    _tracer.TraceEvent(Severity.Error, SystemCodes.TuneCultureMissingMarkdownTag,
                        SystemCodesMessages.MissingMarkdownTag);
                    return false;
                }

                _tracer.TraceEvent(Severity.Information, SystemCodes.TuneCultureSucceeded,
                   string.Format(SystemCodesMessages.TuneCultureSucceeded, culture));


                History.Add(tunedText);
                tunedContent = tunedText;
                return true;
            }
            catch (Exception ex)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.TuneCultureException, ex.Message);
                return false;
            }
        }


        private bool TuneWritingType(string text, WritingType writingType, out string? tunedContent)
        {
            _tracer.TraceEvent(Severity.Information, SystemCodes.TuningWritingType, string.Format(SystemCodesMessages.TuningWritingType, writingType));
            tunedContent = null;

            try
            {
                var prompts = PromptBuilder.TuneWritingType(text, writingType);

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

                string tunedText = content!.ExtractFromMarkdownTag("markdown");

                if (tunedText == null || tunedText.Length == 0)
                {
                    _tracer.TraceEvent(Severity.Error, SystemCodes.TuneWritingTypeMissingMarkdownTag,
                        SystemCodesMessages.MissingMarkdownTag);
                    return false;
                }

                _tracer.TraceEvent(Severity.Information, SystemCodes.TuneWritingTypeSucceeded,
                   string.Format(SystemCodesMessages.TuneWritingTypeSucceeded, writingType));


                History.Add(tunedText);
                tunedContent = tunedText;
                return true;
            }
            catch (Exception ex)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.TuneWritingTypeException, ex.Message);
                return false;
            }
        }
    }
}
