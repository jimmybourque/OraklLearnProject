using JbtiEvolution.OraklLearn.Catalog.Dto.Models;
using JbtiEvolution.OraklLearn.Types.Models;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.Catalog.Dto.SwaggerExamples
{
    public class SearchRequestExample : IExamplesProvider<SearchRequest>
    {
        public SearchRequest GetExamples()
        {
            return new SearchRequest()
            {
                Keywords = "example keywords"
            };
        }
    }

    public class SearchResponseExample : IExamplesProvider<SearchResponse>
    {
        public SearchResponse GetExamples()
        {
            return new SearchResponse()
            {
                Books =
                   [
                       new BookIndexEntry()
                       {
                         Title = "Example Book 1"
                       }
                   ],
                Exams =
                   [
                       new ExamIndexEntry()
                       {
                         Title = "Example Exam 1"
                       }
                   ]
            };
        }
    }
}
