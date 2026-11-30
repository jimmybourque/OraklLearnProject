using JbtiEvolution.OraklLearn.API.Models;
using JbtiEvolution.OraklLearn.Types.Models;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.API.SwaggerExamples
{
    public class BookStructureResponseExample : IExamplesProvider<BookStructureResponse>
    {
        public BookStructureResponse GetExamples() => new()
        {
            Settings = new BookGenerationBookSettingsExample().GetExamples(),
            Structure = new BookStructure()
            {
                Title = "Title of the book",
                Sections =
                [
                    new()
                    {
                        Title = "Section title",
                        Chapters =
                        [
                            new()
                            {
                                Title = "Chapter title",
                                RelatedContents = ["related1", "related2"]
                            }
                        ]
                    }
                ]
            }
        };
    }

    public class BookStructureRequestExample : IExamplesProvider<BookStructureRequest>
    {
        public BookStructureRequest GetExamples()
        {
            return new BookStructureRequest()
            {
                Settings = new BookSettings()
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
                    PresentedInvoice = new Invoice() { Cost = 28 },
                    Subject = "How to build its own plane",
                    Keywords = "aviation, risk, budget, material, diploma"
                }
            };
        }
    }

    public class BookStructureTransactionDtoExample : IExamplesProvider<BookStructureTransactionDto>
    {
        public BookStructureTransactionDto GetExamples()
        {
            var data = new BookStructureTransactionDto();
            data.FillExample();
            return data;
        }
    }
}
