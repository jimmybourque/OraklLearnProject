using JbtiEvolution.OraklLearn.Types.Models;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.API.SwaggerExamples
{
    public class UserProfileExample : IExamplesProvider<UserProfile>
    {
        public UserProfile GetExamples()
        {
            return new UserProfile()
            {
                UserId = "user@domain.com",
                IsEnabled = true,
                Events =
                [
                    new UserProfileEvent()
                    {
                        Date = DateTime.Now,
                        Message = "Message event",
                        TransactionId = Guid.NewGuid()
                    }
                ],
                Collection =
                [
                    new UserContent()
                    {
                        Bid = Guid.NewGuid(),
                        Kind = ContentKinds.Book,
                        Title = "Guide to build a plane",
                        Created = DateTime.Now.AddYears(-2)
                    },
                    new UserContent()
                    {
                        Bid = Guid.NewGuid(),
                        Kind = ContentKinds.Exam,
                        Title = "Practice to build a plane",
                        Created = DateTime.Now.AddYears(-1)
                    }
                ],
                Finance = new FinancialProfile()
                {
                    Credits = 1026,
                    Costing = new CostingProfile()
                    {
                        Minimum = 5M,
                        ImageBook = 0.1M,
                        SectionText = 0.1M,
                        SectionAudio = 0.2M,
                        SectionQuiz = 0.05M,
                        ChapterImage = 0.1M,
                        ChapterTextBase = 0.1M,
                        ChapterTextLevel = 0.1M,
                        ChapterAudioBase = 0.1M,
                        ChapterAudioLevel = 0.05M,
                        ExamChapter = 0.3M,
                        Exam25Questions = 1M,
                        Finetune = 1M,
                        BookStructure = 2M,
                        DeepStructure = 4M
                    }
                }
            };
        }
    }
}
