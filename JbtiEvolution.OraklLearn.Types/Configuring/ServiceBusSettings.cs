namespace JbtiEvolution.OraklLearn.Types.Configuring
{
    public class ServiceBusSettings
    {
        public string ActiveQueue { get; set; }
        public ServiceBusQueueSettings[] Queues { get; set; }
    }

    public class ServiceBusQueueSettings
    {
        public string ClassType { get; set; }
        public string QueueName { get; set; }
        public string ConnectionString { get; set; }
    }
}
