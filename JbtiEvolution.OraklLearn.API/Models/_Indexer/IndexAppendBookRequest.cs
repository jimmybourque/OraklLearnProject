using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models._Indexer
{
    public class IndexAppendBookRequest
    {
        [JsonPropertyName("bid")]
        public Guid BID { get; set; }
    }
}
