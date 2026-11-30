using JbtiEvolution.OraklLearn.Types.Transactions;

namespace JbtiEvolution.OraklLearn.Types.Messaging
{
    public class SpellingCheckMDMessageV1 : StructureMessage
    {
        public SpellingCheckMDMessageV1() {

            Schema = SpellingCheckMdTransaction.SCHEMA;
            Version = 1;
        }
    }
}
