using System.Diagnostics;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    [DebuggerDisplay("Cost={Cost}, ItemCount={Items.Length}")]
    public class Invoice
    {
        [JsonPropertyName("items")]
        public InvoiceItem[]? Items { get; set; }

        [JsonPropertyName("cost")]
        public decimal Cost { get; set; }
    }
}
