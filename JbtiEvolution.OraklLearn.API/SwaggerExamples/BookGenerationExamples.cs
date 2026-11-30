using JbtiEvolution.OraklLearn.API.Models;
using JbtiEvolution.OraklLearn.Types.Models;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.API.SwaggerExamples
{
    public class BookGenerationTransactionDtoExample : IExamplesProvider<BookGenerationTransactionDto>
    {
        public BookGenerationTransactionDto GetExamples()
        {
            var data = new BookGenerationTransactionDto();            
            data.FillExample();
            return data;
        }
    }

    public class BookGenerationBookSettingsExample : IExamplesProvider<BookSettings>
    {
        public BookSettings GetExamples()
        {
            return new BookSettings()
            {
                ChapterCount = 25,
                ChapterImageEnabled = false,
                AudioEnabled = true,
                BookImageEnabled = true,
                QuizEnabled = true,
                SourceEnabled = true,
                Verbosity = 1,
                Skill = "intermediate",
                Language = "en",
                Perspective = "neutral",
                Style = BookStyles.Fact,
                Voice = "female",
                Constraints = new RequestBookConstraints()
                {
                    Audience = "consultants",
                    Job = "aviation",
                    Location = "Canada, Quebec",
                    Period = "2025"
                },
                PresentedInvoice = new Invoice()
                {
                    Cost = 28,
                    Items =
                        [
                            new InvoiceItem()
                            {
                                Name = "SECTION-TEXT",
                                UnitQuantity = 2,
                                UnitCost = 0.3M,
                                UnitCostVerbosity = 0,
                                VerbosityLevel = 0,
                                Total = 0.6M
                            }
                        ]
                },
                Subject = "How to build its own plane",
                Keywords = "aviation, risk, budget, material, diploma"
            };
        }
    }
}
