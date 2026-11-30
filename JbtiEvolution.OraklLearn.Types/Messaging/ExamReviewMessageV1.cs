using JbtiEvolution.OraklLearn.Types.Transactions;

namespace JbtiEvolution.OraklLearn.Types.Messaging
{
    public class ExamReviewMessageV1 : StructureMessage
    {
        public ExamReviewMessageV1() {

            Schema = ExamReviewTransaction.SCHEMA;
            Version = 1;
        }
    }
}
