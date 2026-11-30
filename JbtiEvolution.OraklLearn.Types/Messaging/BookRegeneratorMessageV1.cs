using JbtiEvolution.OraklLearn.Types.Transactions;

namespace JbtiEvolution.OraklLearn.Types.Messaging
{
    public class BookRegeneratorMessageV1: StructureMessage
    {
        public BookRegeneratorMessageV1()
        {
            Schema = BookRegenerationTransaction.SCHEMA;
            Version = 1;
        }
    }
}
