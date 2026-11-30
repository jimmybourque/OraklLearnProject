using JbtiEvolution.OraklLearn.Types.Transactions;

namespace JbtiEvolution.OraklLearn.Types.Messaging
{
    public class ContentWriterMessageV1 : StructureMessage
    {
        public ContentWriterMessageV1() {

            Schema = ContentWriterTransaction.SCHEMA;
            Version = 1;
        }
    }
}
