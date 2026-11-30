using JbtiEvolution.OraklLearn.Types.Models;
using Swashbuckle.AspNetCore.Annotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class BookStructureRequest
    {
        [SwaggerSchema("The user-provided information about the book.")]
        [JsonPropertyName("settings")]
        public required BookSettings Settings { get; set; }
    }
}
