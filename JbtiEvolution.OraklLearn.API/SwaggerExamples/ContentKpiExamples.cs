using JbtiEvolution.OraklLearn.API.Models;
using JbtiEvolution.OraklLearn.Types.Models;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.API.SwaggerExamples
{
    public class ContentKpiExamplesRequestExample : IExamplesProvider<ContentKpiExamplesRequest>
    {
        public ContentKpiExamplesRequest GetExamples()
        {
            return new()
            {
                Content = "The text provided by the user",
                Measure = new ContentKpiMeasureDto
                {
                    CategoryId = 1,
                    CategoryName = "Clarity",
                    Severity = ContentKpiSeverity.Minor,
                    Description = "The text is clear and easy to understand.",
                    Recommendation = "Consider simplifying complex sentences."
                }
            };
        }
    }

    public class ContentKpiExamplesTransactionDtoExample : IExamplesProvider<ContentKpiExamplesTransactionDto>
    {
        public ContentKpiExamplesTransactionDto GetExamples()
        {
            var data = new ContentKpiExamplesTransactionDto()
            {
                Examples = new[]
                 {
                     new ContentKpiExampleDto
                     {
                         Example = "The dog is blue and blue",
                         Recommendation = "Remove 'and blue' because it is redundant."
                     }
                 }
            };

            data.FillExample();
            return data;
        }
    }

    public class ContentKpiTransactionDtoExample : IExamplesProvider<ContentKpiTransactionDto>
    {
        public ContentKpiTransactionDto GetExamples()
        {
            ContentKpiTransactionDto data = new()
            {
                Content = "The text provided by the user",
                Settings = new()
                {
                    Audience = ContentTunerAudience.Student,
                    Language = ContentTunerLanguage.En,
                    Tone = ContentTunerTone.Dramatic,
                    Culture = CultureType.None,
                    WritingType = WritingType.Argumentative
                },
                Kpi = new()
                {
                    Measures = [
                        new ContentKpiMeasureDto
                        {
                            CategoryId = 2,
                            CategoryName = "Engagement",
                            Severity = ContentKpiSeverity.Minor,
                            Description = "The text is engaging and holds the reader's attention.",
                            Recommendation = "Consider adding more examples to enhance engagement."
                        }
                    ]
                }
            };

            data.FillExample();
            return data;
        }
    }


    public class ContentKpiRequestExample : IExamplesProvider<ContentKpiRequest>
    {
        public ContentKpiRequest GetExamples()
        {
            return new()
            {
                Content = "The text provided by the user",
                Settings = new()
                {
                    Audience = ContentTunerAudience.Student,
                    Language = ContentTunerLanguage.En,
                    Tone = ContentTunerTone.Dramatic,
                    Culture = CultureType.None,
                    WritingType = WritingType.Argumentative
                },
                Catalogs = [KpiCatalog.Markdown, KpiCatalog.TextQualityCriteria, KpiCatalog.LegalAspects]
            };
        }
    }
}
