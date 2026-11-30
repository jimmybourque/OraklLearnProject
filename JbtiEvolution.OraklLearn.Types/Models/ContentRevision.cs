using JbtiEvolution.OraklLearn.Types.ContentRevisionComparing;
using Swashbuckle.AspNetCore.Annotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public abstract class ContentRevision
    {
        [SwaggerSchema("The exam version is 0 by default and is incremented each time it is saved.")]
        [JsonPropertyName("version")]
        [JsonPropertyOrder(0)]
        [ComparingIgnore]
        public int Version { get; set; } = 0;
    }
}
