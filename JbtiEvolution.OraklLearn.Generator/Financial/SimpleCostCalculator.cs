using JbtiEvolution.OraklLearn.Types.Storing;
using JbtiEvolution.OraklLearn.Types.Tracing;

using JbtiEvolution.OraklLearn.Types.Models;

namespace JbtiEvolution.OraklLearn.Generator.Financial
{
    public class SimpleCostCalculator(ITracable tracer, IStorage profileStorage, string username)
        : CreditClaimBase(tracer, profileStorage, username)
    {
        public string? CostName { get; set; }
        public decimal? Cost { get; set; }

        public override bool IsValidInvoice(out int? total)
        {
            if (string.IsNullOrWhiteSpace(CostName) || Cost is null)
                throw new InvalidOperationException("A cost name and a presented cost are required.");

            var property = typeof(CostingProfile).GetProperty(CostName);
            if (property?.PropertyType != typeof(decimal))
            {
                total = null;
                return false;
            }

            decimal calculatedCost = (decimal)property.GetValue(CostingProfile!)!;
            total = CostingProfile.GetChargedCredits(calculatedCost);
            return total == Cost;
        }
    }
}
