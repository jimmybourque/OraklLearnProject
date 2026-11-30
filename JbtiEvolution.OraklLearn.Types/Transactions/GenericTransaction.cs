namespace JbtiEvolution.OraklLearn.Types.Transactions
{
    public class GenericTransaction : TransactionBase
    {
        protected override string GetContextLanguage()
        {
            return string.Empty;
        }

        public override string GetLabel() => TransactionMessages.GenericLabel;
    }
}
