using JbtiEvolution.OraklLearn.Types.Models;
using Swashbuckle.AspNetCore.Annotations;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class FinetuneRequest
    {
        [SwaggerSchema("All information provided by the user to fine-tune the book subject.")]
        public required FinetuneSettings Settings { get; set; }

        [SwaggerSchema("The cost provided to the user to fine-tune the subject.")]
        public decimal PresentedCost { get; set; }
    }
}
