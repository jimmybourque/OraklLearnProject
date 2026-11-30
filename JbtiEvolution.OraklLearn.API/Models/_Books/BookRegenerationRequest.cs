using JbtiEvolution.OraklLearn.Types.Models._Books;
using Swashbuckle.AspNetCore.Annotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class BookRegenerationRequest
    {
        [SwaggerSchema("The user-provided specifications about the book.")]
        [JsonPropertyName("settings")]
        public BookRegenerationSettings Settings { get; set; }

        [SwaggerSchema("The user-defined book.")]
        [JsonPropertyName("book")]
        public BookEditorDto Book { get; set; }
    }
}
