using JbtiEvolution.OraklLearn.Types.Models;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class BookDeeperRequest
    {
        public required BookDeeperSettings Settings { get; set; }

        public decimal PresentedCost { get; set; }
    }
}
