using System.Diagnostics;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    [DebuggerDisplay("{Name} {UnitQuantity}x {UnitCost} + {VerbosityLevel}x{UnitCostVerbosity} = {Total}")]
    public class InvoiceItem
    {
        [JsonPropertyName("name")]
        public string Name { get; set; }

        [JsonPropertyName("unitQuantity")]
        public int UnitQuantity { get; set; }

        [JsonPropertyName("unitCost")]
        public decimal UnitCost { get; set; }

        [JsonPropertyName("unitCostVerbosity")]
        public decimal UnitCostVerbosity { get; set; }

        [JsonPropertyName("verbosityLevel")]
        public int VerbosityLevel { get; set; }

        [JsonPropertyName("total")]
        public decimal Total { get; set; }

        public InvoiceItem() { }

        public InvoiceItem(string name, int unitQuantity, decimal unitCost, decimal total)
        {
            Name = name;

            UnitQuantity = unitQuantity;
            UnitCost = TruncateDecimal(unitCost, 2);

            Total = TruncateDecimal(total, 2);
        }

        public InvoiceItem(string name, int unitQuantity, decimal unitCost, int verbosityLevel, decimal unitCostVerbosity, decimal total)
        {
            Name = name;

            UnitQuantity = unitQuantity;
            UnitCost = TruncateDecimal(unitCost, 2);

            VerbosityLevel = verbosityLevel;
            UnitCostVerbosity = TruncateDecimal(unitCostVerbosity, 2);

            Total = TruncateDecimal(total, 2);
        }

        public static decimal TruncateDecimal(decimal value, int decimalPlaces)
        {
            decimal factor = (decimal)Math.Pow(10, decimalPlaces);
            return Math.Truncate(value * factor) / factor;
        }
    }
}
