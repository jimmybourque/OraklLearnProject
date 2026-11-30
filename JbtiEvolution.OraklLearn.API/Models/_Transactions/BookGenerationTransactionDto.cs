using JbtiEvolution.OraklLearn.Types.Transactions;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class BookGenerationTransactionDto : TransactionDto
    {
        public BookGenerationTransactionDto() { }

        public BookGenerationTransactionDto(BookGenerationTransaction data)
            : base(data)
        {

        }

        /// <summary>
        /// Example used by Swagger
        /// </summary>
        internal override void FillExample()
        {
            base.FillExample();
        }
    }
}
