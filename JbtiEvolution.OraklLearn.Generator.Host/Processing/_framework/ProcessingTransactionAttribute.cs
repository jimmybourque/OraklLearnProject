namespace JbtiEvolution.OraklLearn.Generator.Host.Processing
{
    [AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
    public class ProcessingTransactionAttribute : Attribute
    {
        public Type TransactionType { get; }

        public ProcessingTransactionAttribute(Type transactionType)
        {
            TransactionType = transactionType;
        }
    }
}
