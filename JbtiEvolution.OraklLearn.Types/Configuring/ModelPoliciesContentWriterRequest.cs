using Swashbuckle.AspNetCore.Annotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Configuring
{
    public class ModelPoliciesContentWriterRequest
    {
        [SwaggerSchema("Specifies the minimum and maximum number of chapters required to process an AI-assisted writing request.")]
        [JsonPropertyName("chapterCount")]
        public ModelRangeSetting ChapterCount { get; set; }

        [SwaggerSchema("Defines the allowable length of chapter content for processing an AI-assisted writing request.")]
        [JsonPropertyName("contentLength")]
        public ModelRangeSetting ContentLength { get; set; }

        [SwaggerSchema("When WriterExternalReferences is enabled, either that the WriterContent option is enabled, or that the chapter content contains at least the specified value in characters")]
        [JsonPropertyName("extRefsMinContentLength")]
        public int ExtRefsMinContentLength { get; set; }
    }
}
