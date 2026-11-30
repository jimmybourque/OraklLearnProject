namespace JbtiEvolution.OraklLearn.API.Models
{
    public class ServiceBusDto
    {
        public ServiceBusQueueModel[] Queues { get; set; }
        public ServiceBusClassMapModel[] ClassMap { get; set; }

        public void Valid()
        {
            if (Queues == null || Queues.Length == 0)
                throw new ArgumentException("Queues cannot be null or empty.");

            foreach (var queue in Queues)
            {
                if (string.IsNullOrWhiteSpace(queue.QueueName))
                    throw new ArgumentException("QueueName cannot be null or whitespace.");

                if (string.IsNullOrWhiteSpace(queue.ConnectionString))
                    throw new ArgumentException("ConnectionString cannot be null or whitespace.");
            }

            // Check for duplicate queue names and class type
            var queueNames = new HashSet<string>();
            foreach (var queue in Queues)
                if (!queueNames.Add(queue.QueueName))
                    throw new ArgumentException($"Duplicate QueueName found '{queue.QueueName}'.");

            // Be sure that there is only one default queue
            if (Queues.Count(q => q.IsDefault) != 1)
                throw new ArgumentException("A default queue must exist, and only one default queue may be defined.");

            if (ClassMap != null)
            {
                foreach (var classMap in ClassMap)
                {
                    if (string.IsNullOrWhiteSpace(classMap.ClassType))
                        throw new ArgumentException("ClassType cannot be null or whitespace.");

                    if (string.IsNullOrWhiteSpace(classMap.QueueName))
                        throw new ArgumentException("QueueName cannot be null or whitespace.");
                }

                // Check for duplicate class type
                var classTypes = new HashSet<string>();
                foreach (var classMap in ClassMap)
                    if (!classTypes.Add(classMap.ClassType))
                        throw new ArgumentException($"Duplicate ClassType found '{classMap.ClassType}'.");


                // Be sure that all queues in ClassMap exist in Queues
                var queueSet = new HashSet<string>(Queues.Select(q => q.QueueName));

                foreach (var classMap in ClassMap)
                    if (!queueSet.Contains(classMap.QueueName))
                        throw new ArgumentException($"QueueName '{classMap.QueueName}' in ClassMap does not exist in Queues.");
            }
        }
    }

    public class ServiceBusQueueModel
    {
        public string QueueName { get; set; }
        public string ConnectionString { get; set; }
        public bool IsDefault { get; set; }
    }

    public class ServiceBusClassMapModel
    {
        public string ClassType { get; set; }
        public string QueueName { get; set; }
    }
}
