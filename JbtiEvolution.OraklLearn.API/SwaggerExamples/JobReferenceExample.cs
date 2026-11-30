using JbtiEvolution.OraklLearn.API.Models;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.API.SwaggerExamples
{
    public class JobReferenceExample : IExamplesProvider<JobReferenceDto>
    {
        public JobReferenceDto GetExamples()
        {
            return new JobReferenceDto()
            {
                TransactionId = Guid.NewGuid()
            };
        }
    }
}
