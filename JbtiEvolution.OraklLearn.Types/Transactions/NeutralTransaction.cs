namespace JbtiEvolution.OraklLearn.Types.Transactions
{
    public class NeutralTransaction : TransactionBase
    {
        protected override string GetContextLanguage() => throw new NotImplementedException();

        public override string GetLabel() => TransactionMessages.NeutralLabel;
    }
}
