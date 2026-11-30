using Swashbuckle.AspNetCore.Annotations;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class FinetuneSettings
    {
        [SwaggerSchema("Defines the language of the requested data. Supported values are 'en' and 'fr'.")]
        [JsonPropertyName("language")]
        [Length(2,2)]
        public required string Language { get; set; }

        [SwaggerSchema("The user has written the sentence that describes the expected book content.")]
        [JsonPropertyName("subject")]
        [MaxLength(1000)] // Just to prevent large volumes in case of an attack, the rest is validated manually.
        public required string Subject { get; set; }

        [SwaggerSchema("The user has written a few keywords related to the subject.")]
        [JsonPropertyName("keywords")]
        [MaxLength(1000)] // Just to prevent large volumes in case of an attack, the rest is validated manually.
        public required string Keywords { get; set; }
    }
}   
