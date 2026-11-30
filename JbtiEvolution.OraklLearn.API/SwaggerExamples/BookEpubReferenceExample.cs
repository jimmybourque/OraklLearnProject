using JbtiEvolution.OraklLearn.API.Models;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.API.SwaggerExamples
{
    public class BookEpubReferenceExample : IExamplesProvider<BookEpubReference>
    {
        public BookEpubReference GetExamples() => new()
        {
            Url = "https://server.com/book.epub"
        };
    }
}
