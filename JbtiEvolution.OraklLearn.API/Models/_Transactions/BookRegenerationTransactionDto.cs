using JbtiEvolution.OraklLearn.Types.Transactions;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class BookRegenerationTransactionDto: TransactionDto
    {
        public BookRegenerationTransactionDto() { }

        public BookRegenerationTransactionDto(BookRegenerationTransaction data)
            : base(data)
        {

        }
    }
}
