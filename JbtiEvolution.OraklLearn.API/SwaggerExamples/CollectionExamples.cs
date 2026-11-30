using JbtiEvolution.OraklLearn.API.Models;
using JbtiEvolution.OraklLearn.Types.Models;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.API.SwaggerExamples
{
    public class CollectionExamResponseExample : IExamplesProvider<CollectionResponse>
    {
        public CollectionResponse GetExamples()
        {
            return new CollectionResponse()
            {
                Items =
                [
                    new UserContent()
                    {
                         Bid = Guid.NewGuid(),
                         Created = DateTime.Now,
                         Kind = ContentKinds.Exam,
                         Title = "Guide to build a plane"
                    }
                ]
            };
        }
    }

    public class ExamCollectionResponseExample : IExamplesProvider<CollectionResponse>
    {
        public CollectionResponse GetExamples()
        {
            return new CollectionResponse()
            {
                Items =
                [
                    new UserContent()
                    {
                        Bid = Guid.NewGuid(),
                        Kind = ContentKinds.Exam,
                        Title = "Practice to build a plane",
                        Created = DateTime.Now.AddYears(-1)
                    }
                ]
            };
        }
    }

    public class BookCollectionResponseExample : IExamplesProvider<CollectionResponse>
    {
        public CollectionResponse GetExamples()
        {
            return new CollectionResponse()
            {
                Items =
                [
                    new UserContent()
                    {
                        Bid = Guid.NewGuid(),
                        Kind = ContentKinds.Book,
                        Title = "How to build a plane",
                        Created = DateTime.Now.AddDays(37)
                    }
                ]
            };
        }
    }

    public class CollectionBookResponseExample : IExamplesProvider<CollectionResponse>
    {
        public CollectionResponse GetExamples()
        {
            return new CollectionResponse()
            {
                Items =
                [
                    new UserContent()
                    {
                         Bid = Guid.NewGuid(),
                         Created = DateTime.Now,
                         Kind = ContentKinds.Book,
                         Title = "Guide to build a plane"
                    }
                ]
            };
        }
    }
}
