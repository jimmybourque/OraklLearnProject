using JbtiEvolution.OraklLearn.Types.Transactions;

namespace JbtiEvolution.OraklLearn.Types.Messaging
{
    public class ContentKpiMessageV1 : StructureMessage
    {
        public ContentKpiMessageV1() {

            Schema = ContentKpiTransaction.SCHEMA;
            Version = 1;
        }
    }
}
