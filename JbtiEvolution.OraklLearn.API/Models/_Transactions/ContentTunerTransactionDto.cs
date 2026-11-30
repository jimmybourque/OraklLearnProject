using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Transactions;
using Swashbuckle.AspNetCore.Annotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class ContentTunerTransactionDto : TransactionDto
    {
        public ContentTunerTransactionDto() { }

        public ContentTunerTransactionDto(ContentTunerTransaction data)
            : base(data)
        {
            Content = data.Content;
            TunedContent = data.TunedContent;
            Settings = new()
            {
                Audience = data.Settings.Audience,
                Language = data.Settings.Language,
                Tone = data.Settings.Tone,
                WritingType = data.Settings.WritingType,
                Culture = data.Settings.Culture
            };
        }

        [SwaggerSchema("The original text provided by the user.")]
        [JsonPropertyName("content")]
        public string Content { get; set; }

        [SwaggerSchema("The text tuned based on the user settings.")]
        [JsonPropertyName("tunedContent")]
        public string? TunedContent { get; set; }

        [SwaggerSchema("The user specifications.")]
        public ContentTunerSettingsDto Settings { get; set; }
    }


    public class ContentTunerSettingsDto
    {
        [SwaggerSchema("Adapt the wording and structure of the text to suit the reader's profile.")]
        [JsonPropertyName("audience")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public ContentTunerAudience Audience { get; set; }

        [SwaggerSchema("The content's language will be retained if it matches; otherwise, it will be translated.")]
        [JsonPropertyName("language")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public ContentTunerLanguage Language { get; set; }

        [SwaggerSchema("Transform the provided information into a different tone.")]
        [JsonPropertyName("tone")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public ContentTunerTone Tone { get; set; }

        [SwaggerSchema("Adjust the text to the specified writing style.")]
        [JsonPropertyName("writingType")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public WritingType WritingType { get; set; }

        [SwaggerSchema("Adapt the text according to the manner of expression specific to the specified culture.")]
        [JsonPropertyName("culture")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public CultureType Culture { get; set; }
    }
}
