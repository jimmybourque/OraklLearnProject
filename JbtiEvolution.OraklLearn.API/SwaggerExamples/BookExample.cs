using JbtiEvolution.OraklLearn.API.Models;
using JbtiEvolution.OraklLearn.Types;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.API.SwaggerExamples
{
    public class SpellingCheckMDTransactionDtoExample : IExamplesProvider<SpellingCheckMDTransactionDto>
    {
        public SpellingCheckMDTransactionDto GetExamples()
        {
            var data = new SpellingCheckMDTransactionDto()
            {
                Matches = [
                    new()
                    {
                         EntirePhrase = "The dog is runing",
                         Message = "The word \"runing\" is incorrect",
                         Original = "runing",
                         Replacements = ["running"]
                    }
                ]
            };

            data.FillExample();
            return data;
        }
    }

    public class SpellingCheckMdRequestExample : IExamplesProvider<SpellingCheckMdRequest>
    {
        public SpellingCheckMdRequest GetExamples()
        {
            return new SpellingCheckMdRequest()
            {
                Text = "I am looking in the garden. The dog is runing."
            };
        }
    }

    public class BookEditorDtoExample : IExamplesProvider<BookEditorDto>
    {
        public BookEditorDto GetExamples()
        {
            var data = new BookEditorDto()
            {
                Bid = Guid.NewGuid(),
                Date = DateTime.Now.AddDays(-21),
                Title = "My book title",
                Language = "fr",
                Tags = ["keyword1", "keyword2", "keyword2"],
                Summary = "Summary of the book",
                UserId = "user@server.com",
                Version = 3,
                Sections = JsonTool.Copy<List<BookEditorSectionDto>, List<SectionDto>?>(new BookExample().GetExamples().Sections)!,
                KpiReport = new()
                {
                    Kpi = new()
                    {
                        Measures = [
                            new() {
                                Catalog = "",
                                CategoryId = 24,
                                CategoryName = "",
                                Description = "",
                                Examples = [
                                    new()
                                    {
                                        Index = 0,
                                        Example = "",
                                        Recommendation = ""
                                    }
                                ],
                                Recommendation = "",
                                Severity = ""
                            }
                        ]
                    }
                }
            };

            data.Sections?.ForEach(section =>
            {
                section.ETag = "nXDShlJMqJpP";
                section.Chapters?.ForEach(chapter => chapter.ETag = "JnXpPShlDJMq");
            });

            return data;
        }
    }

    public class BookExample : IExamplesProvider<BookDto>
    {
        public BookDto GetExamples()
        {
            return new BookDto()
            {
                Title = "Guide to build a plane",
                Language = "fr",
                Summary = "Best guide to build a plane",
                Tags = ["keyword1", "keyword2"],
                Created = DateTime.Now,
                AudioUrl = "https://server.com/file.mp3",
                ImageUrl = "https://server.com/image.jpg",
                Sections =
                [
                   new()
                   {
                    Title = "Book title",
                    Index = 1,
                    Quiz = new()
                    {
                        Questions =
                        [
                            new()
                            {
                                 Text = "What is a plane designed for?",
                                 Answers =
                                 [
                                     new()
                                     {
                                          IsRight = false,
                                          Text = "A plane can swin in a pool"
                                     },
                                     new()
                                     {
                                          IsRight = true,
                                          Text = "A plane can fly in the sky"
                                     }
                                 ]
                            }
                        ]
                    },
                    Chapters =
                    [
                        new()
                        {
                            Title = "Chapter title",
                            Index = 1,
                            ReadingTime = new TimeSpan(0, 2, 0),
                            ImageUrl = "https://server.com/image.jpg",
                            Content = "Lorem ipsum dolor sit amet, consectetur adipiscing elit.",
                            AudioUrl= "https://server.com/file.mp3",
                            ExternalReferences =
                            [
                                new()
                                {
                                    Authors = ["Jimmy Bourque"],
                                    Kind = "site",
                                    ParutionDate = "March 1075",
                                    Provider = "Provider inc",
                                    Publisher = "ABC House Edition",
                                    Title = "Plane and fun"
                                }
                            ]
                        }
                    ]
                   }
                ]
            };
        }
    }


    public class UploadUrlResponseExample : IExamplesProvider<UploadUrlResponse>
    {
        public UploadUrlResponse GetExamples()
        {
            return new UploadUrlResponse
            {
                Url = "http://server.com/.../00000000-0000-0000-0000-000000000000.CHP001.jpeg"
            };
        }
    }
}
