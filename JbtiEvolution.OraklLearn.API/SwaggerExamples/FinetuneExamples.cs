using JbtiEvolution.OraklLearn.API.Models;
using JbtiEvolution.OraklLearn.Types.Transactions;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.API.SwaggerExamples
{
    public class FinetunePromptTransactionDtoExample : IExamplesProvider<FinetunePromptTransactionDto>
    {
        public FinetunePromptTransactionDto GetExamples()
        {
            var data = new FinetunePromptTransactionDto();
            data.FillExample();            
            return data;
        }
    }

    public class FinetuneRequestExample : IExamplesProvider<FinetuneRequest>
    {
        public FinetuneRequest GetExamples()
        {
            return new FinetuneRequest()
            {
                PresentedCost = 3,
                Settings = new Types.Models.FinetuneSettings()
                {
                    Keywords = "material, avation, international, market, security, risk",
                    Subject = "How to build a plane for my fun",
                    Language = "en"
                }
            };
        }
    }
}
