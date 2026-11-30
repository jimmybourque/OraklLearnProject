using Swashbuckle.AspNetCore.Annotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class CreateRevisionProjectResponse
    {
        [SwaggerSchema("unique identifier for the project.")]
        [JsonPropertyName("projectId")]
        public Guid ProjectId { get; set; }
    }
}
