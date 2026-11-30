using Azure.Messaging.ServiceBus;
using JbtiEvolution.OraklLearn.Diagnostics;
using JbtiEvolution.OraklLearn.Diagnostics.Services;
using JbtiEvolution.OraklLearn.Generator.Host.Processing;
using JbtiEvolution.OraklLearn.Instance.Core.Mutex;
using JbtiEvolution.OraklLearn.Types.Configuring;
using Microsoft.Extensions.Hosting;

namespace JbtiEvolution.OraklLearn.Generator.Host
{
    public class Sheduler : IHostedService, IStatusValidator, IDisposable
    {
        private readonly ProcessorFactory _factory;
        private readonly ServiceBusClient _client;
        private readonly ServiceBusProcessor _processor;
        private readonly ServiceBusSender _sender;
        private bool _disposed;
        private string? _lastOutput = "";
        private readonly IHostApplicationLifetime _hostLifetime;
        private readonly IApplicationInsightsDiagnostics _diagnostics;

        private readonly object _relatedMutexLocker = new();
        private List<string> _relatedMutex = [];

        public Sheduler(
            ProcessorFactory factory,
            IHostApplicationLifetime hostLifetime,
            IApplicationInsightsDiagnostics diagnostics)
        {
            _factory = factory;
            _hostLifetime = hostLifetime;
            _diagnostics = diagnostics;

            ServiceBusQueueSettings? activeQueue = Settings.ServiceBus.Queues.FirstOrDefault(q =>
                q.QueueName.Equals(Settings.ServiceBus.ActiveQueue, StringComparison.OrdinalIgnoreCase));

            if (activeQueue == null)
                throw new Exception(HostMessages.MissingServiceBusSettings);

            _client = new ServiceBusClient(activeQueue.ConnectionString);
            _processor = _client.CreateProcessor(activeQueue.QueueName, new ServiceBusProcessorOptions
            {
                PrefetchCount = 0,
                AutoCompleteMessages = false,
                MaxConcurrentCalls = 1
            });
            _sender = _client.CreateSender(activeQueue.QueueName);

            _processor.ProcessMessageAsync += MessageHandler;
            _processor.ProcessErrorAsync += ErrorHandler;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            await _processor!.StartProcessingAsync(cancellationToken);
            Console.WriteLine(HostMessages.ServiceBusListening);
            Console.WriteLine(HostMessages.ProcessorReady);
        }

        public async Task StopAsync(CancellationToken cancellationToken)
        {
            await _processor!.StopProcessingAsync(cancellationToken);
            Console.WriteLine(HostMessages.ServiceBusStopped);
        }

        public bool CanChangeLockingState(string mutexName)
        {
            lock (_relatedMutexLocker)
                return !_relatedMutex.Any(m => m.Equals(mutexName));
        }

        private async Task MessageHandler(ProcessMessageEventArgs args)
        {
            lock (_relatedMutexLocker)
                _relatedMutex = [];

            string messageBody = args.Message.Body.ToString();
            Console.WriteLine(string.Format(HostMessages.ReceivedMessage, messageBody));

            using CancellationTokenSource messageCancellation =
                CancellationTokenSource.CreateLinkedTokenSource(args.CancellationToken, _hostLifetime.ApplicationStopping);

            messageCancellation.CancelAfter(TimeSpan.FromMinutes(Settings.System.MaximumProcessingDurationMinutes));

            CancellationToken cancellationToken = messageCancellation.Token;
            Task<bool>? processTask = null;
            var processorType = "unknown";

            try
            {
                string schema = args.Message.ContentType;

                // Defer the message if the transaction cannot be executed at this time
                if (!_factory.CanProcess(schema, out List<string> relatedMutexes, out string? error))
                {
                    error = string.Format(HostMessages.PostponedTransaction, error);

                    if (_lastOutput != error)
                    {
                        Console.WriteLine(error);
                        _lastOutput = error;
                    }

                    ServiceBusMessage message = new(args.Message.Body)
                    {
                        ContentType = args.Message.ContentType,
                        MessageId = Guid.NewGuid().ToString("N")
                    };

                    DateTimeOffset scheduledTime = DateTimeOffset.UtcNow.AddSeconds(5);


                    // Re-enqueues a copy of this message, then completes the current one.
                    await _sender.ScheduleMessageAsync(message, scheduledTime, cancellationToken);

                    // Do not pass the cancellation token here; because the message has been re-enqueued,
                    // the current message must be completed.
                    await args.CompleteMessageAsync(args.Message);
                    return;
                }

                IMessageProcessor processor = _factory.GetProcessor(schema, args.Message.Body.ToString(), cancellationToken);
                processorType = processor.GetType().Name;

                // Every processor execution is reported under the common metric name,
                // with the processor type as its dimension.
                _diagnostics.TrackProcessorExecution(processorType);

                lock (_relatedMutexLocker)
                    _relatedMutex = relatedMutexes;

                processTask = processor.ProcessAsync(cancellationToken);
                DateTime lastLease = DateTime.Now;

                await Task.Delay(1000, cancellationToken);

                while (!processTask.IsCompleted)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    if (DateTime.Now.AddSeconds(-5) > lastLease)
                    {
                        await args.RenewMessageLockAsync(args.Message, cancellationToken);
                        lastLease = DateTime.Now;
                    }

                    await Task.Delay(2000, cancellationToken);
                }

                bool processorSucceeded = await processTask;
                if (!processorSucceeded)
                {
                    _diagnostics.TrackProcessorExecutionError(processorType);
                }

                await args.CompleteMessageAsync(args.Message, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Normal path during service shutdown or message cancellation.
                // Wait for the processor to observe cancellation before leaving the handler.
                if (processTask is not null)
                {
                    try
                    {
                        await processTask;
                    }
                    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                    {
                        // Expected: the processor observed the same cancellation.
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine(HostMessages.MessageHandlerException, ex.Message);
                    }
                }

                // Leave the message unsettled so Service Bus can make it available again.
            }
            catch (Exception ex)
            {
                Console.WriteLine(HostMessages.MessageHandlerException, ex.Message);
                if (processTask?.IsFaulted == true)
                {
                    _diagnostics.TrackProcessorExecutionError(processorType);
                }
                _diagnostics.TrackException(
                    ex,
                    "Generator processor execution failed.",
                    new Dictionary<string, string>
                    {
                        [DiagnosticsDimensionNames.ProcessorType] = processorType,
                        ["processor.schema"] = args.Message.ContentType
                    });

                if (!cancellationToken.IsCancellationRequested)
                {
                    await args.DeadLetterMessageAsync(args.Message, cancellationToken: cancellationToken);
                }
            }
            finally
            {
                lock (_relatedMutexLocker)
                    _relatedMutex = [];
            }
        }

        private Task ErrorHandler(ProcessErrorEventArgs args)
        {
            Console.WriteLine(HostMessages.MessageHandlerException, args.Exception?.Message);
            _diagnostics.TrackException(args.Exception, "Service Bus processor error.");
            return Task.CompletedTask;
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _processor?.DisposeAsync().AsTask().GetAwaiter().GetResult();
            _client?.DisposeAsync().AsTask().GetAwaiter().GetResult();

            _disposed = true;
        }
    }
}
