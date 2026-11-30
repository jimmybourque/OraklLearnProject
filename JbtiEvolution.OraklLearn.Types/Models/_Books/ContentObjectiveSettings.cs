using Swashbuckle.AspNetCore.Annotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class ContentObjectiveSettings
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

        public virtual List<ValidationMessage> Valid(bool atLeastOne = true)
        {
            List<ValidationMessage> messages = [];

            if (Audience == ContentTunerAudience.Unknown)
                messages.Add(new ValidationMessage(TypesCodes.Model_AudienceValueNotSupported,
                    string.Format(TypesMessages.Model_EnumValueNotSupported, nameof(Audience))));

            if (Language == ContentTunerLanguage.Unknown)
                messages.Add(new ValidationMessage(TypesCodes.Model_LanguageValueNotSupported,
                    string.Format(TypesMessages.Model_EnumValueNotSupported, nameof(Language))));

            if (Tone == ContentTunerTone.Unknown)
                messages.Add(new ValidationMessage(TypesCodes.Model_ToneValueNotSupported,
                    string.Format(TypesMessages.Model_EnumValueNotSupported, nameof(Tone))));

            return [.. messages];
        }

        public override string ToString()
        {
            return $"{nameof(Language)}: {Language}, {nameof(Audience)}: {Audience}, {nameof(Tone)}: {Tone}, " +
                $"{nameof(WritingType)}: {WritingType}, {nameof(Culture)}: {Culture}";
        }
    }

    public enum ContentTunerAudience
    {
        Unknown = 0,
        None = 1,
        Children = 2,
        Adult = 3,
        Student = 4,
        Job = 5
    }

    public enum ContentTunerLanguage
    {
        Unknown = 0,
        None = 1,
        Fr = 2,
        En = 3
    }

    public enum ContentTunerTone
    {
        Unknown = 0,
        None = 1,
        Neutral = 2,
        Serious = 3,
        Humorous = 4,
        Ironic = 5,
        Dramatic = 6,
        Narrative = 7,
        Touching = 8,
        Negative = 9,
        Positive = 10
    }
}
