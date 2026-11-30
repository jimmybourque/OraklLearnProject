using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Transactions;
using Swashbuckle.AspNetCore.Annotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class ContentKpiExamplesTransactionDto : TransactionDto
    {
        public ContentKpiExamplesTransactionDto() { }

        public ContentKpiExamplesTransactionDto(ContentKpiExamplesTransaction data)
            : base(data)
        {
            Examples = JsonTool.Copy<ContentKpiExampleDto[], ContentKpiExample[]>(data.Examples)!;
        }

        [SwaggerSchema("The list of examples found within the text content.")]
        [JsonPropertyName("examples")]
        public ContentKpiExampleDto[] Examples { get; set; }
    }

    public class ContentKpiExampleDto
    {
        [SwaggerSchema("Example found within the text content.")]
        [JsonPropertyName("example")]
        public string Example { get; set; }

        [SwaggerSchema("Recommendation to improve the text based on the example found.")]
        [JsonPropertyName("recommendation")]
        public string Recommendation { get; set; }
    }

    public class ContentKpiTransactionDto : TransactionDto
    {
        public ContentKpiTransactionDto() { }

        public ContentKpiTransactionDto(ContentKpiTransaction data)
            : base(data)
        {
            Content = data.Content;
            Settings = new()
            {
                Audience = data.Settings.Audience,
                Language = data.Settings.Language,
                Tone = data.Settings.Tone,
                WritingType = data.Settings.WritingType,
                Culture = data.Settings.Culture
            };

            Kpi = JsonTool.Copy<ContentKpiDto, ContentKpi?>(data.Kpi);
        }

        [SwaggerSchema("The text provided by the user.")]
        [JsonPropertyName("content")]
        public string Content { get; set; }

        [SwaggerSchema("The user specifications.")]
        [JsonPropertyName("settings")]
        public ContentKpiSettingsDto Settings { get; set; }

        [SwaggerSchema("The content kpi analysis result.")]
        [JsonPropertyName("kpi")]
        public ContentKpiDto? Kpi { get; set; }
    }


    public class ContentKpiSettingsDto
    {
        [SwaggerSchema("What is the profile of the reader?")]
        [JsonPropertyName("audience")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public ContentTunerAudience Audience { get; set; }

        [SwaggerSchema("In which language is the content text written?")]
        [JsonPropertyName("language")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public ContentTunerLanguage Language { get; set; }

        [SwaggerSchema("In what tone should the content be presented?")]
        [JsonPropertyName("tone")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public ContentTunerTone Tone { get; set; }

        [SwaggerSchema("What type of writing is required?")]
        [JsonPropertyName("writingType")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public WritingType WritingType { get; set; }

        [SwaggerSchema("What population is the content intended for?")]
        [JsonPropertyName("culture")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public CultureType Culture { get; set; }
    }

    public class ContentKpiDto
    {
        [SwaggerSchema("The list of all categories generated during the in-depth KPI analysis.")]
        [JsonPropertyName("measures")]
        public List<ContentKpiMeasureDto> Measures { get; set; } = [];
    }

    public class ContentKpiMeasureDto
    {
        [SwaggerSchema("The unique identifier of the category.")]
        [JsonPropertyName("categoryId")]
        public int CategoryId { get; set; }

        [SwaggerSchema("The category of the indicator.")]
        [JsonPropertyName("categoryName")]
        public string CategoryName { get; set; }

        [SwaggerSchema("The severity level associated with that category.")]
        [JsonPropertyName("severity")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public ContentKpiSeverity Severity { get; set; }

        [SwaggerSchema("Explanation justifying the severity obtained for that category")]
        [JsonPropertyName("description")]
        public string Description { get; set; }

        [SwaggerSchema("If possible, a recommendation to improve the text.")]
        [JsonPropertyName("recommendation")]
        public string Recommendation { get; set; }

        [SwaggerSchema("KPIs are organized by catalog, allowing users to filter by catalog.")]
        [JsonPropertyName("catalog")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public KpiCatalog Catalog { get; set; }
    }
}
