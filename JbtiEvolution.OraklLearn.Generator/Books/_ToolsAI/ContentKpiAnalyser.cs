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
    public class ContentKpiAnalyser
    {
        private readonly ITracable _tracer;
        private readonly IInferenceScopes _inference;
        private readonly SystemSettings _systemSettings;
        private readonly string _language;
        private readonly CancellationToken _cancellationToken;


        public ContentKpiAnalyser(SystemSettings systemSettings, ITracable tracer, IInferenceScopes inference,
            string language, CancellationToken cancellationToken)
        {
            _systemSettings = systemSettings ?? throw new ArgumentNullException(nameof(systemSettings));
            _tracer = tracer ?? throw new ArgumentNullException(nameof(tracer));
            _inference = inference ?? throw new ArgumentNullException(nameof(inference));
            _language = language ?? throw new ArgumentNullException(nameof(language));
            _cancellationToken = cancellationToken;
        }


        /// <summary>
        /// Analyses the provided content against the specified settings and build-in indicators 
        /// and returns a KPI object with measures.
        /// </summary>
        public bool AnalyseContent(string content, ContentObjectiveSettings settings, KpiCatalog[] catalogs,
            out ContentKpi? kpi)
        {
            kpi = null;

            if (catalogs == null || catalogs.Length == 0)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.ContentKpiAnalyserAtLeastOneCatalog, 
                    SystemCodesMessages.ContentKpiAnalyserAtLeastOneCatalog);
                return false;
            }

            if (string.IsNullOrWhiteSpace(content))
            {
                _tracer.TraceEvent(Severity.Error,
                    SystemCodes.ContentKpiMissingText1, SystemCodesMessages.ContentKpiMissingText);
                return false;
            }

            ContentKpi tmpKpi = new() { Measures = [] };
            List<Task> tasks = [];

            if (catalogs.Contains(KpiCatalog.TextQualityCriteria))
                tasks.Add(Task.Run(() => AnalyseKpi(tmpKpi, content, settings, KpiCatalog.TextQualityCriteria)));

            if (catalogs.Contains(KpiCatalog.ReadabilityIndices))
                tasks.Add(Task.Run(() => AnalyseKpi(tmpKpi, content, settings, KpiCatalog.ReadabilityIndices)));

            if (catalogs.Contains(KpiCatalog.LegalAspects))
                tasks.Add(Task.Run(() => AnalyseKpi(tmpKpi, content, settings, KpiCatalog.LegalAspects)));

            if (catalogs.Contains(KpiCatalog.TruthFacets))
                tasks.Add(Task.Run(() => AnalyseKpi(tmpKpi, content, settings, KpiCatalog.TruthFacets)));

            if (catalogs.Contains(KpiCatalog.Markdown))
                tasks.Add(Task.Run(() => AnalyseKpi(tmpKpi, content, settings, KpiCatalog.Markdown)));

            Task.WaitAll([.. tasks]);

            if (_tracer.HasError)
                return false;

            kpi = new()
            {
                Measures = [.. tmpKpi.Measures.OrderByDescending(k => k.Severity)]
            };

            return true;
        }


        /// <summary>
        /// Finds examples for a specific KPI measure in the provided content.
        /// </summary>
        public bool FindExamples(string content, ContentKpiMeasure measure, out ContentKpiExample[]? examples)
        {
            examples = null;

            if (string.IsNullOrWhiteSpace(content))
            {
                _tracer.TraceEvent(Severity.Error,
                    SystemCodes.ContentKpiMissingText2, SystemCodesMessages.ContentKpiMissingText);
                return false;
            }

            try
            {
                StringBuilder sb = new();
                sb.AppendLine($"[{measure.CategoryName}]");
                sb.AppendLine(measure.Description);
                sb.AppendLine(measure.Recommendation);
                AppendSpecialKpiMentions(measure, sb);

                var prompts = PromptBuilder.FindKpiExamples(content, sb.ToString(), _language);

                RequestChat request = new(_inference.DefaultChat.Model, prompts)
                {
                    MaxTokens = _systemSettings.ContentMaxTokens,
                    Temperature = 0.3F,
                    TopP = 0.3F,
                    FrequencyPenalty = 0.0F,
                    PresencePenalty = 0.0F,
                    OutputFormat = LlmOutputFormat.Json
                };

                (var json, IncomeUsage? usage) = _inference.DefaultChat
                    .CompleteChat(request, MethodBase.GetCurrentMethod()!.Name, _cancellationToken).GetAwaiter().GetResult();

                if (json == null)
                    return false;

                if (!LlmOutputGuard.TryParseStrictJson(json,
                    out ContentKpiExamples? foundExamples) ||
                    foundExamples?.Examples is null ||
                    foundExamples.Examples.Any(example => string.IsNullOrWhiteSpace(example.Example)))
                {
                    _tracer.TraceEvent(Severity.Error, SystemCodes.FindExamplesMissingJsonTag,
                        SystemCodesMessages.MissingJsonTag);
                    return false;
                }

                _tracer.TraceEvent(Severity.Information, SystemCodes.FindExamplesSucceeded,
                   SystemCodesMessages.FindExamplesSucceeded);

                examples = foundExamples!.Examples;
                return true;
            }
            catch (Exception ex)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.FindExamplesException, ex.Message);
                return false;
            }
        }


        /// <summary>
        /// Appends special mentions for specific KPI categories, such as Markdown.
        /// </summary>
        private void AppendSpecialKpiMentions(ContentKpiMeasure measure, StringBuilder sb)
        {
            if (measure.Catalog == KpiCatalog.Markdown)
                sb.AppendLine(Templates.Prompt_ContentKpi_MarkdownMention);
        }


        /// <summary>
        /// Analyses a specific KPI step and append the result.
        /// </summary>
        private bool AnalyseKpi(ContentKpi kpi, string text, ContentObjectiveSettings settings, KpiCatalog catalog)
        {
            _tracer.TraceEvent(Severity.Information,
                SystemCodes.ContentKpiAnalyseKpi,
                string.Format(SystemCodesMessages.ContentKpiAnalyseKpi, catalog));

            try
            {
                var prompts = PromptBuilder.ContentKpi(text, settings, _language, catalog);

                RequestChat request = new(_inference.DefaultChat.Model, prompts)
                {
                    MaxTokens = _systemSettings.ContentMaxTokens,
                    Temperature = 0.3F,
                    TopP = 0.3F,
                    FrequencyPenalty = 0.0F,
                    PresencePenalty = 0.0F,
                    OutputFormat = LlmOutputFormat.Json
                };

                (var content, IncomeUsage? usage) = _inference.DefaultChat
                    .CompleteChat(request, MethodBase.GetCurrentMethod()!.Name, _cancellationToken).GetAwaiter().GetResult();

                if (content == null)
                    return false;

                if (!LlmOutputGuard.TryParseStrictJson(content, out ContentKpi? outkpi) ||
                    outkpi?.Measures is null ||
                    outkpi.Measures.Any(measure =>
                        measure.CategoryId < 0 ||
                        string.IsNullOrWhiteSpace(measure.CategoryName) ||
                        string.IsNullOrWhiteSpace(measure.Description) ||
                        !Enum.IsDefined(measure.Severity)))
                {
                    _tracer.TraceEvent(Severity.Error, SystemCodes.ContentKpiMissingJsonTag,
                        SystemCodesMessages.MissingJsonTag);
                    return false;
                }

                _tracer.TraceEvent(Severity.Information, SystemCodes.ContentKpiSucceeded,
                   SystemCodesMessages.ContentKpiSucceeded);

                if (outkpi?.Measures!.Count > 0)
                {
                    outkpi.Measures.ForEach(m => m.Catalog = catalog);

                    lock (kpi)
                        kpi.Measures.AddRange(outkpi.Measures);
                }

                return true;
            }
            catch (Exception ex)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.ContentKpiException, ex.Message);
                return false;
            }
        }
    }
}
