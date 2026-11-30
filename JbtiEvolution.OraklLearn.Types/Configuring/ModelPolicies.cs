using Swashbuckle.AspNetCore.Annotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Configuring
{
    public class ModelPolicies
    {
        [SwaggerSchema("Data structure policies for the book editor DTO models used by the user application.")]
        [JsonPropertyName("book")]
        public ModelPoliciesBookSettings Book { get; set; }

        [SwaggerSchema("Settings when sending a request to the AI-assisted writing processor.")]
        [JsonPropertyName("contentWriterRequest")]
        public ModelPoliciesContentWriterRequest ContentWriterRequest { get; set; }
    }
}