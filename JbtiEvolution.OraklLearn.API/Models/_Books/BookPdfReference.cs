using Newtonsoft.Json;
using Swashbuckle.AspNetCore.Annotations;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class BookPdfReference
    {
        [SwaggerSchema("Download link for the PDF version of the book.")]
        [JsonProperty("url")]
        public string Url { get; set; }
    }
}
