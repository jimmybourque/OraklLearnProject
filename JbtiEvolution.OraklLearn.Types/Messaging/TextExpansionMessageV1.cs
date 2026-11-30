using JbtiEvolution.OraklLearn.Types.Transactions;

namespace JbtiEvolution.OraklLearn.Types.Messaging
{
    public class TextExpansionMessageV1 : StructureMessage
    {
        public TextExpansionMessageV1() {

            Schema = TextExpansionTransaction.SCHEMA;
            Version = 1;
        }
    }
}
