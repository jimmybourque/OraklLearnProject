using JbtiEvolution.OraklLearn.API.Models;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Validading;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.API.SwaggerExamples
{
    public class ExamEditorRequestExample : IExamplesProvider<ExamEditorRequest>
    {
        public ExamEditorRequest GetExamples()
        {
            return new ExamEditorRequest()
            {
                Bid = Guid.NewGuid(),
                Eid = Guid.NewGuid(),
                Date = DateTime.Now.ToString("d MMMM yyyy", Thread.CurrentThread.CurrentUICulture),
                CountdownMinutes = 60,
                CountdownOption = "mandatory",
                Title = "Practice building a plane",
                UserId = "user@domain.com",
                Version = 2,
                Scores = Helper.CreateScore(),
                Questions = Helper.CreateQuestions()
            };
        }
    }

    public class ExamEditorResponseExample : IExamplesProvider<ExamEditorResponse>
    {
        public ExamEditorResponse GetExamples()
        {
            return new ExamEditorResponse()
            {
                Bid = Guid.NewGuid(),
                Eid = Guid.NewGuid(),
                Date = DateTime.Now,
                CountdownMinutes = 60,
                CountdownOption = "mandatory",
                Title = "Practice building a plane",
                UserId = "user@domain.com",
                Version = 2,
                Scores = Helper.CreateScore(),
                Questions = Helper.CreateQuestions()
            };
        }
    }

    public class ExamEditorUserCacheExample : IExamplesProvider<ExamEditorUserCacheDto>
    {
        public ExamEditorUserCacheDto GetExamples()
        {
            return new ExamEditorUserCacheDto()
            {
                Bid = Guid.NewGuid(),
                Eid = Guid.NewGuid(),
                Date = DateTime.Now.ToString("d MMMM yyyy", Thread.CurrentThread.CurrentUICulture),
                CountdownMinutes = 60,
                CountdownOption = "mandatory",
                Title = "Practice building a plane",
                UserId = "user@domain.com",
                Version = 2,
                Scores = Helper.CreateScore(),
                Questions = Helper.CreateQuestions()
            };
        }
    }

    public class ExamEditorReviewRequestExample : IExamplesProvider<ExamEditorReviewRequest>
    {
        public ExamEditorReviewRequest GetExamples()
        {
            return new ExamEditorReviewRequest()
            {
                Language = "en",
                Questions = Helper.CreateQuestions()
            };
        }
    }

    internal static class ExamExample
    {
        internal static Exam GenerateExample()
        {
            return new Exam()
            {
                Bid = Guid.NewGuid(),
                Date = DateTime.Now,
                Eid = Guid.NewGuid(),
                Title = "Guide to build a plane",
                Version = 3,
                CountdownMinutes = 45,
                CountdownOption = "mandatory",
                Questions =
                [
                    new ExamQuestion()
                        {
                            References = ["Jimmy Bourque, 2015, book publisher...?"],
                            Index = 1,
                            ChapterIndex = 10,
                            ChapterName = "Material specification",
                            SectionIndex = 2,
                            SectionName = "Construction phrase",
                            Kind = "select",
                            QuestionText = "What are the key aerodynamic principles...",
                            Affirmation = "Go to namespace JbtiEvolution.OraklLearn.Types.Validading to read Question Schemas",
                            Answers =
                            [
                                new ExamQuestionAnswer()
                                {
                                    Text = "Longitudinal stability",
                                    IsValid = true
                                },
                                new ExamQuestionAnswer()
                                {
                                    Text = "Thrust-to-Width Ratio",
                                    IsValid = false
                                }
                            ],
                            Explanation = "Longitudinal stability: Achieved through..."
                        }
                ],
                Scores = new ExamScores()
                {
                    Scrambled = 2,
                    Choices = 2,
                    FindError = 2,
                    Flow = 4,
                    Text = 5,
                    Intruder = 2,
                    YesNo = 1,
                    LineLink = 3,
                    MatrixCategory = 5,
                    Select = 2,
                    WordBox = 4
                }
            };
        }
    }

    public class ExamGenerationTransactionDtoExample : IExamplesProvider<ExamGenerationTransactionDto>
    {
        public ExamGenerationTransactionDto GetExamples()
        {
            var data = new ExamGenerationTransactionDto();
            data.FillExample();
            return data;
        }
    }

    public class ExamSettingsExample : IExamplesProvider<ExamSettings>
    {
        public ExamSettings GetExamples()
        {
            return new()
            {
                Language = "en",
                Bid = Guid.NewGuid(),
                Countdown = 60,
                CountdownOption = "optional",
                Questions = 75,
                PresentedCost = 18,
                PresentedChapterCount = 12,

                ChoicesWeighting = 5,
                FindErrorWeighting = 2,
                FlowWeighting = 3,
                IntruderWeighting = 1,
                LineLinkWeighting = 3,
                MatrixCategoryWeighting = 4,
                WordBoxWeighting = 3,
                TextWeighting = 5,
                SelectWeighting = null,
                ScrambledWeighting = null,
                YesNoWeighting = 1,
            };
        }
    }

    public class ExamReviewTransactionDtoExample : IExamplesProvider<ExamReviewTransactionDto>
    {
        public ExamReviewTransactionDto GetExamples()
        {
            var data = new ExamReviewTransactionDto();
            data.FillExample();
            data.Questions = Helper.CreateQuestions();
            return data;
        }
    }

    public class GetQuestionSchemasExample : IExamplesProvider<GetQuestionSchemasResponse>
    {
        public GetQuestionSchemasResponse GetExamples()
        {
            return new GetQuestionSchemasResponse
            {
                Questions = ValidatorFactory.GetSchemas()
            };
        }
    }
}
