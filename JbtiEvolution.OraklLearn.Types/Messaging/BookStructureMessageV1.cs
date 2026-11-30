using JbtiEvolution.OraklLearn.Types.Transactions;

namespace JbtiEvolution.OraklLearn.Types.Messaging
{
    public class BookStructureMessageV1 : StructureMessage
    {
        public BookStructureMessageV1() {

            Schema = BookStructureTransaction.SCHEMA;
            Version = 1;
        }
    }
}
