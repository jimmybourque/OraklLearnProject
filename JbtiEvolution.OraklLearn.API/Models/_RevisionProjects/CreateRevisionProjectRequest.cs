using Swashbuckle.AspNetCore.Annotations;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class CreateRevisionProjectRequest
    {
        [SwaggerSchema("The name of the revision project.")]
        [JsonPropertyName("name")]
        [MaxLength(300)]
        public string Name { get; set; }

        [SwaggerSchema("The level of engagement influences the number of questions asked during a review session.")]
        [JsonPropertyName("effortLevel")]
        public int EffortLevel { get; set; }

        [SwaggerSchema("Unique identifier of all exams to include in the revision project.")]
        [JsonPropertyName("eids")]
        public List<Guid> Eids { get; set; }
    }
}
