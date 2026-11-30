using JbtiEvolution.OraklLearn.API.Models;
using JbtiEvolution.OraklLearn.Types.Models;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.API.SwaggerExamples
{
    public class CreateRevisionProjectRequestExample : IExamplesProvider<CreateRevisionProjectRequest>
    {
        public CreateRevisionProjectRequest GetExamples()
        {
            return new CreateRevisionProjectRequest()
            {
                Name = "My project name",
                Eids = [Guid.NewGuid(), Guid.NewGuid()]
            };
        }
    }

    public class ReviewingPlanDtoExample : IExamplesProvider<ReviewingPlanDto>
    {
        public ReviewingPlanDto GetExamples()
        {
            return new ReviewingPlanDto()
            {
                ReviewChapters = [
                    new()
                    {
                        Bid = Guid.NewGuid(),
                        Title= "Build your own plane",
                        Chapters = [
                            new ()
                            {
                                Index = 3,
                                Title = "Risk and caveats"
                            }
                        ]
                    }
                ],
                MasteryChapters = [
                    new()
                    {
                        Bid = Guid.NewGuid(),
                        ChapterIndex = 4
                    },
                    new()
                    {
                        Bid = Guid.NewGuid(),
                        ChapterIndex = 8,
                        SectionIndex = 3
                    }
                ]
            };
        }
    }

    public class CreateRevisionProjectResponseExample : IExamplesProvider<CreateRevisionProjectResponse>
    {
        public CreateRevisionProjectResponse GetExamples()
        {
            return new CreateRevisionProjectResponse()
            {
                ProjectId = Guid.NewGuid()
            };
        }
    }

    public class RevisionSessionDtoExample : IExamplesProvider<RevisionSessionDto>
    {
        public RevisionSessionDto GetExamples()
        {
            return new RevisionSessionDto()
            {
                Id = Guid.NewGuid(),
                StartedDate = DateTime.Now.AddDays(-3),
                IsActive = true,
                SuccessRate = 77,
                QuestionsBlock = new Types.Models.RevisionProjectQuestionsBlock()
                {
                    Questions = Helper.CreateQuestions()
                }
            };
        }
    }

    public class DeleteRevisionSessionDtoExample : IExamplesProvider<RevisionSessionDto>
    {
        public RevisionSessionDto GetExamples()
        {
            return new RevisionSessionDto()
            {
                Id = Guid.NewGuid(),
                StartedDate = DateTime.Now.AddDays(-3),
                EndedDate = DateTime.Now.AddDays(-1),
                IsActive = false,
                SuccessRate = 77,
            };
        }
    }

    public class RevisionProjectQuestionsBlockDtoExample : IExamplesProvider<RevisionProjectQuestionsBlockDto>
    {
        public RevisionProjectQuestionsBlockDto GetExamples()
        {
            return new RevisionProjectQuestionsBlockDto()
            {
                QuestionCount = 45,
                ProgressValue = 20,
                Questions = Helper.CreateQuestions()
            };
        }
    }

    public class RevisionProjectQuestionAnswersBlockDtoExample : IExamplesProvider<RevisionProjectAnswersBlockDto>
    {
        public RevisionProjectAnswersBlockDto GetExamples()
        {
            return new RevisionProjectAnswersBlockDto()
            {
                Answers = Helper.CreateQuestions(),
                NoAnsweredIndex = [1, 2, 3, 4]
            };
        }
    }

    public class RevisionProjectAnswersBlockDtoExample : IExamplesProvider<RevisionProjectAnswersBlockDto>
    {
        public RevisionProjectAnswersBlockDto GetExamples()
        {
            return new RevisionProjectAnswersBlockDto()
            {
                Answers = Helper.CreateQuestions()
            };
        }
    }

    public class RevisionProjectCollectionDtoExample : IExamplesProvider<RevisionProjectCollectionDto>
    {
        public RevisionProjectCollectionDto GetExamples()
        {
            return new RevisionProjectCollectionDto()
            {
                Items =
                [
                    new()
                    {
                        Id = Guid.NewGuid(),
                        Name = "End-of-year: building a plane",
                        Exams = new()
                        {
                            new ()
                            {
                            Eid = Guid.NewGuid(),
                            Bid = Guid.NewGuid(),
                            Title = "Mechanics in depth of a plane",
                            Date = DateTime.Now.AddMonths(-2).AddDays(-13)
                            },
                            new ()
                            {
                            Eid = Guid.NewGuid(),
                            Bid = Guid.NewGuid(),
                            Title = "Materials to build a plane in compliance with regulations",
                            Date = DateTime.Now.AddMonths(-2).AddDays(-13)
                            }
                        },
                        Date = DateTime.Now.AddDays(-3),
                        Sessions =
                        [
                            new()
                            {
                                Id = Guid.NewGuid(),
                                IsActive = false,
                                SuccessRate = 68,
                                StartedDate = DateTime.Now.AddDays(-5),
                                EndedDate = DateTime.Now.AddDays(-3)
                            },
                            new()
                            {
                                Id = Guid.NewGuid(),
                                IsActive = true,
                                SuccessRate = null,
                                StartedDate = DateTime.Now.AddDays(-1)
                            }
                        ]
                    }
                ],
                MaxExamsCountPolicy = 3
            };
        }
    }
}
