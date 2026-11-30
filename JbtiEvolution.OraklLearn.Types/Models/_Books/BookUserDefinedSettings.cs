using Swashbuckle.AspNetCore.Annotations;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class BookUserDefinedSettings
    {
        [SwaggerSchema("The user-defined book.")]
        [JsonPropertyName("book")]
        public Book Book { get; set; }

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

        [SwaggerSchema("The details about the invoice presented to the user.")]
        [JsonPropertyName("presentedInvoice")]
        public Invoice PresentedInvoice { get; set; }
    }
}
