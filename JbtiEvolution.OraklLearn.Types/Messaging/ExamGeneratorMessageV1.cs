using JbtiEvolution.OraklLearn.Types.Transactions;

namespace JbtiEvolution.OraklLearn.Types.Messaging
{
    public class ExamGeneratorMessageV1 : StructureMessage
    {
        public ExamGeneratorMessageV1() {

            Schema = ExamGenerationTransaction.SCHEMA;
            Version = 1;
        }
    }
}
