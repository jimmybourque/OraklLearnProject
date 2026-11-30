using Azure.Messaging.ServiceBus;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Messaging;

namespace JbtiEvolution.OraklLearn.Core
{
    public static class MessageSender
    {
        public static async Task Send<T>(string connectionString, string queueName, T message,
            CancellationToken cancellationToken = default)
            where T : StructureMessage
        {
            ServiceBusClient client = new(connectionString);
            ServiceBusSender sender = client.CreateSender(queueName);

            try
            {
                ServiceBusMessage order = new(JsonTool.From(message))
                {
                    ContentType = message.Schema
                };

                await sender.SendMessageAsync(order, cancellationToken);
            }
            finally
            {
                await sender.DisposeAsync();
                await client.DisposeAsync();
            }
        }
    }
}
