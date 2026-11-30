using JbtiEvolution.OraklLearn.Types.Transactions;

namespace JbtiEvolution.OraklLearn.Types.Messaging
{
    public class ContentKpiExamplesMessageV1 : StructureMessage
    {
        public ContentKpiExamplesMessageV1() {

            Schema = ContentKpiExamplesTransaction.SCHEMA;
            Version = 1;
        }
    }
}
