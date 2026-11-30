using JbtiEvolution.OraklLearn.API.Models;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.API.SwaggerExamples
{
    public class ContentTunerTransactionDtoExample : IExamplesProvider<ContentTunerTransactionDto>
    {
        public ContentTunerTransactionDto GetExamples()
        {
            ContentTunerTransactionDto data = new()
            {
                Content = "The text provided by the user",
                TunedContent = "The tuned text after processing.",
                Settings = new()
                {
                    Audience = Types.Models.ContentTunerAudience.Student,
                    Language = Types.Models.ContentTunerLanguage.En,
                    Tone = Types.Models.ContentTunerTone.Dramatic,
                    Culture = Types.Models.CultureType.None,
                    WritingType = Types.Models.WritingType.Argumentative
                }
            };

            data.FillExample();
            return data;
        }
    }


    public class ContentTunerRequestExample : IExamplesProvider<ContentTunerRequest>
    {
        public ContentTunerRequest GetExamples()
        {
            return new()
            {
                Content = "The text provided by the user",
                Settings = new()
                {
                    Audience = Types.Models.ContentTunerAudience.Student,
                    Language = Types.Models.ContentTunerLanguage.En,
                    Tone = Types.Models.ContentTunerTone.Dramatic,
                    Culture = Types.Models.CultureType.None,
                    WritingType = Types.Models.WritingType.Argumentative
                }
            };
        }
    }
}
