using JbtiEvolution.OraklLearn.Types.Transactions;

namespace JbtiEvolution.OraklLearn.Types.Messaging
{
    public class FinetunePromptMessageV1 : StructureMessage
    {
        public FinetunePromptMessageV1() {

            Schema = FinetunePromptTransaction.SCHEMA;
            Version = 1;
        }
    }
}
