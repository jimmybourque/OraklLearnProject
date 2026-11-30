using JbtiEvolution.OraklLearn.Types.Transactions;

namespace JbtiEvolution.OraklLearn.Types.Messaging
{
    public class BookDeeperStructureMessageV1 : StructureMessage
    {
        public BookDeeperStructureMessageV1() {

            Schema = BookDeeperStructureTransaction.SCHEMA;
            Version = 1;
        }
    }
}
