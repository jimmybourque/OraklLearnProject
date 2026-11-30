using JbtiEvolution.OraklLearn.API.Models;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.API.SwaggerExamples
{
    public class StructureTextTransactionDtoExample : IExamplesProvider<StructureTextTransactionDto>
    {
        public StructureTextTransactionDto GetExamples()
        {
            StructureTextTransactionDto data = new()
            {
                Content = "The text provided by the user",
                StructuredContent = "The structured text after processing"
            };

            data.FillExample();
            return data;
        }
    }

    public class StructureTextRequestExample : IExamplesProvider<StructureTextRequest>
    {
        public StructureTextRequest GetExamples()
        {
            return new()
            {
                Content = "The text provided by the user"
            };
        }
    }
}
