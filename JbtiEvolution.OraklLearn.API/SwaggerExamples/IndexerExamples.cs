using JbtiEvolution.OraklLearn.API.Models._Indexer;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.API.SwaggerExamples
{
    public class IndexAppendBookRequestExample : IExamplesProvider<IndexAppendBookRequest>
    {
        public IndexAppendBookRequest GetExamples()
        {
            return new IndexAppendBookRequest()
            {
                BID = Guid.NewGuid()
            };
        }
    }
}
