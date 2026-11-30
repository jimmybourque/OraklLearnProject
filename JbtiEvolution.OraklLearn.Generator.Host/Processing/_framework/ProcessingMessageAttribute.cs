namespace JbtiEvolution.OraklLearn.Generator.Host.Processing
{
    [AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
    public class ProcessingMessageAttribute : Attribute
    {
        public Type MessageType { get; }
        public ProcessingMessageAttribute(Type messageType)
        {
            MessageType = messageType;
        }
    }
}
