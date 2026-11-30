using JbtiEvolution.OraklLearn.API.Models;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.API.SwaggerExamples
{
    public class TextExpansionTransactionDtoExample : IExamplesProvider<TextExpansionTransactionDto>
    {
        public TextExpansionTransactionDto GetExamples()
        {
            TextExpansionTransactionDto data = new()
            {
                Content = "The text provided by the user",
                ExpandedContent = "The expanded text after processing",
                Level = Types.Models.TextExpansionLevel.Moderate
            };

            data.FillExample();
            return data;
        }
    }


    public class TextExpansionRequestExample : IExamplesProvider<TextExpansionRequest>
    {
        public TextExpansionRequest GetExamples()
        {
            return new()
            {
                Content = "The text provided by the user",
                Level = Types.Models.TextExpansionLevel.Moderate
            };
        }
    }
}
