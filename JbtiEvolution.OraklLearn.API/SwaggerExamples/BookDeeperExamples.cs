using JbtiEvolution.OraklLearn.API.Models;
using JbtiEvolution.OraklLearn.Types.Models;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.API.SwaggerExamples
{
    public class BookDeeperRequestExample : IExamplesProvider<BookDeeperRequest>
    {
        public BookDeeperRequest GetExamples()
        {
            return new BookDeeperRequest()
            {
                PresentedCost = 4,
                Settings = new BookDeeperSettings()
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
                    Subject = "How to build its own plane",
                    Keywords = "aviation, risk, budget, material, diploma",
                    Bid = Guid.NewGuid()
                }
            };
        }
    }

    public class BookDeeperStructureTransactionDtoExample : IExamplesProvider<BookDeeperStructureTransactionDto>
    {
        public BookDeeperStructureTransactionDto GetExamples()
        {
            var data = new BookDeeperStructureTransactionDto();
            data.FillExample();
            return data;
        }
    }
}