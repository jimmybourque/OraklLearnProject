namespace JbtiEvolution.OraklLearn.Generator.Host.Processing
{
    public class SchemaClassMap
    {
        public Type ProcessorType { get; set; }
        public Type TransactionType { get; set; }
        public Type MessageType { get; set; }
        public List<string> MutexRestrictions { get; set; } = [];
    }
}
