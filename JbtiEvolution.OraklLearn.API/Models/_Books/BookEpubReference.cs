using Newtonsoft.Json;
using Swashbuckle.AspNetCore.Annotations;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class BookEpubReference
    {
        [SwaggerSchema("Download link for the EPUB version of the book.")]
        [JsonProperty("url")]
        public string Url { get; set; }
    }
}
