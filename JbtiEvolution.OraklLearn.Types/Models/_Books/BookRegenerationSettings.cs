using Swashbuckle.AspNetCore.Annotations;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models._Books
{
    public class BookRegenerationSettings
    {
        [SwaggerSchema("Specify whether a book cover image is generated.")]
        [JsonPropertyName("bookImageEnabled")]
        public bool BookImageEnabled { get; set; }

        [SwaggerSchema("Specify whether an image is generated for each chapter.")]
        [JsonPropertyName("chapterImageEnabled")]
        public bool ChapterImageEnabled { get; set; }

        [SwaggerSchema("Specify whether audio files are generated.")]
        [JsonPropertyName("audioEnabled")]
        public bool AudioEnabled { get; set; }

        [SwaggerSchema("Voice IDs for the audiobook 'male', 'female' and 'random'.")]
        [JsonPropertyName("voice")]
        [MaxLength(15)]
        public required string Voice { get; set; }

        [SwaggerSchema("Specify whether a quiz is generated at the end of each section.")]
        [JsonPropertyName("quizEnabled")]
        public bool QuizEnabled { get; set; }

        [SwaggerSchema("Specify whether sources related to the chapter content are documented.")]
        [JsonPropertyName("sourceEnabled")]
        public bool SourceEnabled { get; set; }

        [SwaggerSchema("The details about the invoice presented to the user.")]
        [JsonPropertyName("presentedInvoice")]
        public Invoice? PresentedInvoice { get; set; }


        public virtual ValidationMessage[] Valid()
        {
            List<ValidationMessage> messages = [];

            if (!BookSettings.VOICES.Any(e => e.Equals(Voice?.ToLower()) == true))
                messages.Add(new(TypesCodes.Model_UnsupportedVoiceType2, TypesMessages.Model_UnsupportedVoiceType));

            return [.. messages];
        }
    }
}
