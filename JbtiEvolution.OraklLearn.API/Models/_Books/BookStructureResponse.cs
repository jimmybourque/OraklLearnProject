using JbtiEvolution.OraklLearn.Types.Models;
using Swashbuckle.AspNetCore.Annotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class BookStructureResponse
    {
        [SwaggerSchema("The user-provided specifications about the book.")]
        [JsonPropertyName("settings")]
        public BookSettings? Settings { get; set; }

        [SwaggerSchema("The book's structure for sections and chapters")]
        [JsonPropertyName("structure")]
        public BookStructure Structure { get; set; }
    }
}
