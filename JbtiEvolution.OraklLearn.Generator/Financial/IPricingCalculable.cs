using JbtiEvolution.OraklLearn.Types.Models;

namespace JbtiEvolution.OraklLearn.Generator.Financial
{
    public interface IPricingCalculable
    {
        public void Reset();

        public bool CanPreauthorized(Guid jobId);

        public bool CanClaim(Guid jobId, Type jobType, UserContent? entry = null);
    }
}
