using JbtiEvolution.OraklLearn.Connectors.AzureBlob;
using JbtiEvolution.OraklLearn.Core;
using JbtiEvolution.OraklLearn.Generator.Tracing;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using JbtiEvolution.OraklLearn.Types.Transactions;
using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace JbtiEvolution.OraklLearn.Generator.Host.Processing
{
    public abstract class MessageProcessorBase<TRANSACTION> : IMessageProcessor
        where TRANSACTION : TransactionBase, new()
    {
        private string? _started = null;
        private readonly ConsoleTracer _consoleTracer;
        protected readonly TracerList Tracer;
        protected readonly BookTracer BookTracer;
        private readonly object _transactionStatesLocker = new();

        private CancellationTokenSource? _resourceMonitorCancellation;
        private Task? _resourceMonitorTask;

        protected CancellationToken CancellationToken { get; private set; }

        protected States State { get; set; }

        private string _messageSchema;
        public string MessageSchema => _messageSchema;

        private readonly TRANSACTION _transaction;
        protected TRANSACTION Transaction => _transaction;

        protected readonly AzBlobStorage TracingStorage = new(new(Settings.TracingStorage.AccountName,
                Settings.TracingStorage.ContainerName, Settings.TracingStorage.AccessKey));

        protected readonly AzBlobStorage ProfileStorage = new(new(Settings.ProfileStorage.AccountName,
                Settings.ProfileStorage.ContainerName, Settings.ProfileStorage.AccessKey));

        protected readonly AzBlobStorage CatalogStorage = new(new(Settings.CatalogStorage.AccountName,
                Settings.CatalogStorage.ContainerName, Settings.CatalogStorage.AccessKey));

        protected readonly AzBlobStorage WorkingStorage = new(new(Settings.WorkingStorage.AccountName,
                Settings.WorkingStorage.ContainerName, Settings.WorkingStorage.AccessKey));


        public MessageProcessorBase(TRANSACTION transaction, string schema, CancellationToken cancellationToken)
        {
            _transaction = transaction ?? throw new ArgumentNullException(nameof(transaction));

            if (string.IsNullOrEmpty(schema))
                throw new ArgumentNullException(nameof(schema));

            _messageSchema = schema;
            CancellationToken = cancellationToken;

            Thread.CurrentThread.CurrentUICulture = new CultureInfo(Transaction.GetContextCulture());


            TracerList lTracer = new();

            _consoleTracer = new ConsoleTracer(ConsoleTracer.VerboseLevels.Error);
            lTracer.Add(_consoleTracer);

            BookTracer = new BookTracer();
            BookTracer.OnSave += SaveTracingData;
            lTracer.Add(BookTracer);
            Tracer = lTracer;

        }


        /// <summary>
        /// Executes the processor workload asynchronously.
        /// </summary>
        protected abstract Task<bool> RunAsync(CancellationToken cancellationToken);


        /// <summary>
        /// Override to add custom values to the transaction.
        /// </summary>
        protected virtual void UpdateTransaction(TRANSACTION transaction) { }


        /// <summary>
        /// Trigger synchronization of tracing information to the tracing storage.
        /// </summary>
        protected void SaveTrace()
        {
            SaveTracingData([.. BookTracer.LogsStrings], []);
        }


        /// <summary>
        /// Execute the code of the implemented processor.
        /// </summary>
        public async Task<bool> ProcessAsync(CancellationToken cancellationToken)
        {
            // The processor implementations are currently synchronous. Run them on a
            // worker thread while still propagating the host/message cancellation token.
            return await ProcessCoreAsync(cancellationToken);
        }


        private async Task<bool> ProcessCoreAsync(CancellationToken cancellationToken)
        {
            CancellationToken = cancellationToken;
            cancellationToken.ThrowIfCancellationRequested();

            Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo(Transaction.GetContextCulture());

            _started = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            State = States.Running;

            TraceStartingSystemInformation();

            if (IsMessageTooOld(out string? ageError))
            {
                Tracer.TraceEvent(Severity.Error, HostCodes.StaleMessageRejected, ageError!);
                State = States.Error;
                SaveTrace();
                return false;
            }

            // Daily request moderation
            if (!UserCounters.CanIncrement(Transaction.UserId, ProfileStorage, Tracer, GetType().Name, Settings.System.ProcessorLimits))
            {
                State = States.Error;
                SaveTrace();
                return false;
            }

            Stopwatch sw = new();

            try
            {
                BookTracer.StartSync();

                _resourceMonitorCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                _resourceMonitorTask = ResourceMonitorLoopAsync(_resourceMonitorCancellation.Token);

                sw.Start();

                if (await RunAsync(cancellationToken))
                    State = States.Completed;
                else
                    State = States.Error;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                Tracer.TraceEvent(Severity.Error, HostCodes.TransactionCanceledByHost, HostMessages.TransactionCanceledByHost);
                State = States.Error;
            }
            catch (Exception ex)
            {
                Tracer.TraceEvent(Severity.Error, HostCodes.ProcessException, ex.GetInnerException());
                State = States.Error;
            }
            finally
            {
                sw.Stop();
                await BookTracer.StopSync();

                await StopResourceMonitorAsync();

                TraceEndingSystemInformation(sw);

                SaveTrace();
            }

            if (State == States.Error)
                SilentAddFailureEventToProfile();

            return State == States.Completed;
        }

        private bool IsMessageTooOld(out string? error)
        {
            const string format = "yyyyMMdd-HHmmss";

            if (!DateTime.TryParseExact(Transaction.Created, format, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out DateTime created))
            {
                error = string.Format(HostMessages.RejectedMessageInvalidTimestamp, Transaction.Id);
                return true;
            }

            TimeSpan age = DateTime.Now - created;

            ProcessorSettings? processorSettings = Settings.System.ProcessorSettings?
                .FirstOrDefault(settings => string.Equals(settings.Key, GetType().Name, StringComparison.Ordinal));

            int maxMessageAgeSeconds = processorSettings?.MaxMessageAgeSeconds
                ?? Settings.System.DefaultMaxMessageAgeSeconds;

            if (age <= TimeSpan.FromSeconds(maxMessageAgeSeconds))
            {
                error = null;
                return false;
            }

            error = string.Format(HostMessages.RejectedMessageExpired,
                Transaction.Id, Math.Round(age.TotalSeconds, 1), maxMessageAgeSeconds);
            return true;
        }


        /// <summary>
        /// The transaction failed, so we add a failure event to the user profile. This is done silently, 
        /// without throwing exceptions. If the failure event cannot be added, we just log to the console 
        /// and continue.
        /// </summary>
        protected void SilentAddFailureEventToProfile()
        {
            try
            {
                string id = new ProfileIdentity(Transaction.TenantId, Transaction.ObjectId).StorageId;

                var tracer = new LogTracer();

                ETagJsonStorage? readResult = ProfileStorage.ReadJsonWithETag(tracer, id);

                if (readResult == null || tracer.Logs.Any(l => l.Severity == Severity.Error))
                    return;

                AdminUserProfile profile = JsonTool.To<AdminUserProfile>(readResult.Json)!;

                profile.Events.Add(new UserProfileEvent()
                {
                    Date = DateTime.Now,
                    ConfirmedDate = DateTime.Now,
                    TransactionId = Transaction.Id,
                    TraceId = Transaction.Id,
                    Message = string.Format(HostMessages.ProcessingTransactionFailed, Transaction.GetLabel())
                });

                string json = JsonTool.From(profile);

                ProfileStorage.WriteJsonIfMatch(tracer, id, json, readResult.ETag);

                if (tracer.Logs.Any(l => l.Severity == Severity.Error))
                {
                    _consoleTracer.TraceEvent(Severity.Error, HostCodes.ProfileUpdateException,
                        string.Format(HostMessages.ProfileUpdateException, Transaction.UserId, Transaction.Id));
                }
            }
            catch (Exception ex)
            {
                _consoleTracer.TraceEvent(Severity.Error, HostCodes.ProfileUpdateException,
                    string.Format(HostMessages.ProfileUpdateException, Transaction.UserId, Transaction.Id));

                _consoleTracer.TraceEvent(Severity.Error, HostCodes.ProfileUpdateException, ex.Message);
            }
        }


        private void TraceStartingSystemInformation()
        {
            string threadId = string.Format(HostMessages.StartProcessorTaskId, Transaction.Id, Environment.CurrentManagedThreadId, MessageSchema);
            string device = string.Format(HostMessages.SystemInfo2, Environment.MachineName, Environment.UserName, Environment.OSVersion, Environment.IsPrivilegedProcess);
            string runtime = string.Format(HostMessages.SystemInfo3, Environment.Version);

            Tracer.TraceEvent(Severity.Information, HostCodes.StartProcessorTaskId, $">>> {threadId}");

            Tracer.TraceEvent(Severity.Information, HostCodes.SystemInformation1, SystemTools.GetSystemInfo());
            Tracer.TraceEvent(Severity.Information, HostCodes.SystemInformation2, device);
            Tracer.TraceEvent(Severity.Information, HostCodes.SystemInformation3, runtime);
        }


        private void TraceEndingSystemInformation(Stopwatch sw)
        {
            string threadId = string.Format(HostMessages.StopProcessorTaskId, Transaction.Id, Environment.CurrentManagedThreadId, MessageSchema, sw.Elapsed);

            Tracer.TraceEvent(Severity.Information, HostCodes.StopProcessorTaskId, $">>> {threadId}");
            Tracer.TraceEvent(Severity.Information, HostCodes.SystemInformation4, SystemTools.GetSystemInfo());
        }


        /// <summary>
        /// Trigger synchronization of tracing information to the tracing storage.
        /// </summary>
        private void SaveTracingData(string[] logs, List<BookEntry> book)
        {
            try
            {
                var states = new TRANSACTION()
                {
                    Id = Transaction.Id,
                    UserId = Transaction.UserId,
                    Created = Transaction.Created,
                    Started = _started,
                    Updated = DateTime.Now.ToString("yyyyMMdd-HHmmss"),
                    Logs = logs,
                    State = State
                };

                // Serialize transaction snapshots so concurrent trace callbacks cannot
                // overwrite each other's writes at the destination.
                lock (_transactionStatesLocker)
                {
                    UpdateTransaction(states);

                    string json = JsonTool.From(states);
                    byte[] buffer = Encoding.UTF8.GetBytes(json);

                    TracingStorage.Write(Tracer, Transaction.Id.ToString(), buffer,
                        "json", "application/json", "T00000", true);
                }
            }
            catch (Exception ex)
            {
                Tracer.TraceEvent(Severity.Error, SystemCodes.BookTracerOnSaveException, ex.Message);
            }
        }

        /// <summary>
        /// Memory and vCPU are monitored each [n] seconds.
        /// </summary>
        private async Task ResourceMonitorLoopAsync(CancellationToken cancellationToken)
        {
            DateTime nextTrace = DateTime.Now.AddSeconds(Settings.System.ResourceMonitorInterval);

            while (!cancellationToken.IsCancellationRequested)
            {
                if (DateTime.Now >= nextTrace)
                {
                    Tracer.TraceEvent(Severity.Information, HostCodes.SystemInformation5, SystemTools.GetSystemInfo());
                    nextTrace = DateTime.Now.AddSeconds(Settings.System.ResourceMonitorInterval);
                }

                await Task.Delay(250, cancellationToken);
            }
        }

        private async Task StopResourceMonitorAsync()
        {
            CancellationTokenSource? cancellation = _resourceMonitorCancellation;
            Task? monitorTask = _resourceMonitorTask;

            if (cancellation is null || monitorTask is null)
                return;

            cancellation.Cancel();

            try
            {
                await monitorTask;
            }
            catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
            {
                // Expected during processor completion or cancellation.
            }
            finally
            {
                cancellation.Dispose();
                _resourceMonitorCancellation = null;
                _resourceMonitorTask = null;
            }
        }
    }
}
