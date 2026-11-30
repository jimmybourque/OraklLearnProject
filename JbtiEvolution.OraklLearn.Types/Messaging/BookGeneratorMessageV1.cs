using JbtiEvolution.OraklLearn.Types.Transactions;

namespace JbtiEvolution.OraklLearn.Types.Messaging
{
    public class BookGeneratorMessageV1 : StructureMessage
    {
        public BookGeneratorMessageV1() {

            Schema = BookGenerationTransaction.SCHEMA;
            Version = 1;
        }
    }
}
