using JbtiEvolution.OraklLearn.Types.Transactions;

namespace JbtiEvolution.OraklLearn.Types.Messaging
{
    public class StructureTextMessageV1 : StructureMessage
    {
        public StructureTextMessageV1() {

            Schema = StructureTextTransaction.SCHEMA;
            Version = 1;
        }
    }
}
