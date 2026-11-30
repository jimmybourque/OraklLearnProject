using Azure.Messaging.ServiceBus;
using JbtiEvolution.OraklLearn.Instance.Core.Mutex;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Messaging;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using Microsoft.Extensions.Options;
using System.Text;
using System.Text.Json;

namespace JbtiEvolution.OraklLearn.Indexer.Services;

public sealed class QueueListenerService(
    IndexingCommandProcessor indexationProcessor,
    ProfileRelationshipCommandProcessor relationshipProcessor,
    IOptions<ServiceBusSettings> serviceBusOptions,
    ILogger<QueueListenerService> logger,
    StorageMutex dataIntegrityMutex) : IAsyncDisposable
{
    private readonly ServiceBusSettings _serviceBusSettings = serviceBusOptions.Value;
    private ServiceBusClient? _client;
    private ServiceBusProcessor? _listener;
    private IndexingCommandProcessor _indexingProcessor = indexationProcessor;
    private ProfileRelationshipCommandProcessor _relationshipProcessor = relationshipProcessor;

    private readonly TimeSpan _dataIntegrityWaitTimeout =
        TimeSpan.FromMinutes(serviceBusOptions.Value.DataIntegrityAllowedMinutes);

    private static readonly TimeSpan _dataIntegrityPollInterval = TimeSpan.FromSeconds(3);

    /// <summary>
    /// Creates and starts the Service Bus processor with configured message parallelism.
    /// </summary>
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        const int MaxParallelism = 1;

        _client = new ServiceBusClient(_serviceBusSettings.ConnectionString);

        _listener = _client.CreateProcessor(
            _serviceBusSettings.QueueName,
            new ServiceBusProcessorOptions
            {
                AutoCompleteMessages = false,
                MaxConcurrentCalls = MaxParallelism,
                PrefetchCount = 0
            });

        _listener.ProcessMessageAsync += ProcessMessageAsync;
        _listener.ProcessErrorAsync += ProcessErrorAsync;

        await _listener.StartProcessingAsync(cancellationToken);

        logger.LogInformation(string.Format(IndexerMessages.ListenerStarted,
            _serviceBusSettings.QueueName, MaxParallelism));
    }


    /// <summary>
    /// Stops receiving new Service Bus messages.
    /// </summary>
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_listener == null)
            return;

        await _listener.StopProcessingAsync(cancellationToken);

        logger.LogInformation(string.Format(IndexerMessages.ListenerStopped, _serviceBusSettings.QueueName));
    }


    /// <summary>
    /// Deserializes one Service Bus message, processes it, and completes or dead-letters it.
    /// </summary>
    private async Task ProcessMessageAsync(ProcessMessageEventArgs args)
    {
        string messageBody = args.Message.Body.ToString();
        LogTracer tracer = new();

        try
        {
            await WaitForDataIntegrityMutexAsync(args);

            StructureMessage message = JsonTool.To<StructureMessage>(messageBody, true)
                ?? throw new JsonException(IndexerMessages.InvalidServiceBusMessage);

            Console.WriteLine(">> " + string.Format(IndexerMessages.ProcessingMessageBegun, DateTime.Now, message.TransactionId));
            bool result;

            switch (message.Schema)
            {
                case IndexingCommandMessage.SCHEMA:

                    if (message.Version != IndexingCommandMessage.VERSION)
                        throw new Exception(string.Format(IndexerMessages.UnsupportedEventMessage, message.Schema, message.Version));

                    result = await ProcessIndexingMessage(messageBody, tracer);
                    break;

                case ProfileRelationshipCommandMessage.SCHEMA:

                    if (message.Version != ProfileRelationshipCommandMessage.VERSION)
                        throw new Exception(string.Format(IndexerMessages.UnsupportedEventMessage, message.Schema, message.Version));

                    result = await ProcessProfileRelationshipMessage(messageBody, tracer);
                    break;

                default:
                    throw new Exception(string.Format(IndexerMessages.UnsupportedEventMessage, message.Schema, message.Version));
            }

            if (!result)
            {
                Console.WriteLine(messageBody);
                throw new Exception(IndexerMessages.ProcessingMessageFailed);
            }

            await args.CompleteMessageAsync(args.Message, args.CancellationToken);
            Console.WriteLine("<< " + string.Format(IndexerMessages.ProcessingMessageFinished, DateTime.Now, message.TransactionId));
        }
        catch (OperationCanceledException) when (args.CancellationToken.IsCancellationRequested)
        {
            // Service Bus or application shutdown: leave the message unsettled for redelivery.
            logger.LogInformation("Message processing was cancelled: {MessageId}", args.Message.MessageId);
        }
        catch (Exception ex)
        {
            string error = string.Format(IndexerMessages.ServiceBusMessageFailed, args.Message.MessageId);

            Console.WriteLine($"<< {error}");
            logger.LogError(ex, error);

            string report = BuildDeadLetterReport(tracer, ex);

            await args.DeadLetterMessageAsync(
                args.Message,
                deadLetterReason: "IndexingFailed",
                deadLetterErrorDescription: Truncate(report, 4096),
                cancellationToken: args.CancellationToken);
        }
    }

    /// <summary>
    /// Waits until the data-integrity mutex is released before processing the message.
    /// The Service Bus message lock is renewed while waiting, and the operation stops
    /// when the message is cancelled or the maximum wait time is reached.
    /// </summary>
    /// <param name="args">The Service Bus message context and cancellation token.</param>
    /// <exception cref="TimeoutException">Thrown when the data-integrity mutex remains locked beyond the allowed wait time.</exception>
    /// <exception cref="OperationCanceledException">Thrown when message processing is cancelled.</exception>
    private async Task WaitForDataIntegrityMutexAsync(ProcessMessageEventArgs args)
    {
        DateTime deadline = DateTime.UtcNow.Add(_dataIntegrityWaitTimeout);

        while (dataIntegrityMutex.IsLocked)
        {
            TimeSpan remaining = deadline - DateTime.UtcNow;

            if (remaining <= TimeSpan.Zero)
                throw new TimeoutException(IndexerMessages.DataIntegrityLockedLongerAllowed);

            TimeSpan delay = remaining < _dataIntegrityPollInterval ? remaining : _dataIntegrityPollInterval;

            await Task.Delay(delay, args.CancellationToken);
            await args.RenewMessageLockAsync(args.Message, args.CancellationToken);
        }
    }


    private async Task<bool> ProcessIndexingMessage(string messageBody, LogTracer tracer)
    {
        IndexingCommandMessage command =
            JsonTool.To<IndexingCommandMessage>(messageBody, true)
            ?? throw new JsonException(IndexerMessages.InvalidServiceBusMessage);

        return await _indexingProcessor.RunCommand(command, tracer);
    }


    private async Task<bool> ProcessProfileRelationshipMessage(string messageBody, LogTracer tracer)
    {
        ProfileRelationshipCommandMessage command =
            JsonTool.To<ProfileRelationshipCommandMessage>(messageBody, true)
            ?? throw new JsonException(IndexerMessages.InvalidServiceBusMessage);

        return await _relationshipProcessor.RunCommand(command, tracer);
    }


    private static string BuildDeadLetterReport(LogTracer tracer, Exception ex)
    {
        const string TAB = "  ";

        StringBuilder sb = new();

        // Adding the exception details
        sb.AppendLine(IndexerMessages.ExceptionLabel);
        sb.AppendLine(ex.Message);
        Exception? cursor = ex.InnerException;

        while (cursor != null)
        {
            sb.AppendLine(TAB + cursor.Message);
            cursor = cursor.InnerException;
        }

        // Adding the tracing details
        sb.AppendLine(IndexerMessages.TraceLabel);
        tracer.Logs.ForEach(l => sb.AppendLine(TAB + l.ToString()));

        return sb.ToString();
    }


    /// <summary>
    /// Logs Service Bus processor-level failures that occur outside a specific message handler.
    /// </summary>
    private Task ProcessErrorAsync(ProcessErrorEventArgs args)
    {
        logger.LogError(args.Exception,
            string.Format(IndexerMessages.ServiceBusProcessorError, args.ErrorSource, args.EntityPath));

        return Task.CompletedTask;
    }


    /// <summary>
    /// Releases the Service Bus processor and client resources.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        if (_listener != null)
        {
            _listener.ProcessMessageAsync -= ProcessMessageAsync;
            _listener.ProcessErrorAsync -= ProcessErrorAsync;

            await _listener.DisposeAsync();
        }

        if (_client != null)
            await _client.DisposeAsync();
    }


    /// <summary>
    /// Limits a string to the maximum length accepted by Service Bus dead-letter descriptions.
    /// </summary>
    private static string Truncate(string value, int maxLength)
    {
        return value.Length <= maxLength ? value : value[..maxLength];
    }
}
