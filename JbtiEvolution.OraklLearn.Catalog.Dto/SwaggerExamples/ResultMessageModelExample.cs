using JbtiEvolution.OraklLearn.Types.Models;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.Catalog.Dto.SwaggerExamples
{
    public class ResultMessageModelExample : IExamplesProvider<ResultMessageDto>
    {
        public ResultMessageDto GetExamples()
        {
            return new ResultMessageDto()
            {
                Code = 15305,
                Message = "This is the explanation of why the error was thrown"
            };
        }
    }
}
