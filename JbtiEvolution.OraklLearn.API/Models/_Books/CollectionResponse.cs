using JbtiEvolution.OraklLearn.Types.Models;
using Swashbuckle.AspNetCore.Annotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class CollectionResponse
    {
        [SwaggerSchema("List of contents")]
        [JsonPropertyName("items")]
        public UserContent[] Items { get; set; } = [];
    }
}
