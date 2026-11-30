using JbtiEvolution.OraklLearn.Types.Transactions;

namespace JbtiEvolution.OraklLearn.Types.Messaging
{
    public class ContentTunerMessageV1 : StructureMessage
    {
        public ContentTunerMessageV1() {

            Schema = ContentTunerTransaction.SCHEMA;
            Version = 1;
        }
    }
}
