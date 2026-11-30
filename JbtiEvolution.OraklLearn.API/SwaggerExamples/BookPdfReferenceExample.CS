using JbtiEvolution.OraklLearn.API.Models;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.API.SwaggerExamples
{
    public class BookPdfReferenceExample : IExamplesProvider<BookPdfReference>
    {
        public BookPdfReference GetExamples() => new()
        {
            Url = "https://server.com/book.pdf"
        };
    }
}
