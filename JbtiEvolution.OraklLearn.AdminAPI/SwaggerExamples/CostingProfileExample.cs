using JbtiEvolution.OraklLearn.Types.Models;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.AdminAPI.SwaggerExamples;

public sealed class CostingProfileExample : IExamplesProvider<CostingProfile>
{
    public CostingProfile GetExamples()
    {
        return new CostingProfile()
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
        };
    }
}
