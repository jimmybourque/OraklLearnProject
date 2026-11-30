using JbtiEvolution.OraklLearn.Connectors.AzureBlob;
using JbtiEvolution.OraklLearn.Connectors.AzureBlob.Models;
using JbtiEvolution.OraklLearn.Core.Threading;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Tracing;
using Microsoft.Extensions.Hosting;
using System.Reflection;

namespace JbtiEvolution.OraklLearn.Instance.Core.Mutex
{
    public class StorageMutex : BackgroundService
    {
        /// <summary>
        /// The wait value is intentionally high and is used only to prevent a deadlock
        /// in case of network, storage, or other issues.
        /// </summary>
        private const int ACQUIRING_LOCKING_WAIT = 20000;

        private readonly AzBlobStorage _storage;
        private readonly ThreadingDataType<bool?> _isLocked = new(null);
        private readonly MutexSettings _settings;

        private readonly List<IStatusValidator> _validators = [];
        private readonly SemaphoreSlim _locker = new(1, 1);
        private string _lastAlert = ""; // Used to avoid repeating the same output message.

        private bool _runFirstTime = true;

        public string Name { get; private set; }
        public string? InstanceName { get; private set; } = null;
        public string MutexID { get; private set; }

        public bool IsLocked
        {
            get
            {
                if (_isLocked.Value.HasValue)
                    return _isLocked.Value.Value;

                // Do not perform a synchronous network call from a property.
                // Until the first async heartbeat completes, fail closed.
                return true;
            }
        }


        /// <summary>
        /// Use this constructor for the owner of the mutex.
        /// </summary>
        public StorageMutex(string mutexName, BlobSettings mutexStorage, MutexSettings settings)
        {
            if (string.IsNullOrWhiteSpace(mutexName)) throw new ArgumentNullException(nameof(mutexName));
            _ = mutexStorage ?? throw new ArgumentNullException(nameof(mutexStorage));
            _ = settings ?? throw new ArgumentNullException(nameof(settings));

            _storage = new AzBlobStorage(mutexStorage);

            MutexID = mutexName;
            Name = $"{MutexID}/mutex";

            Console.WriteLine(string.Format(CoreMessages.AuditingMutex, Name, settings!.HeartBeatSecondsInterval));
            _settings = settings;

            MutexRegistry.Register(this);
        }


        /// <summary>
        /// Use this constructor for the instance monitoring the mutex.
        /// </summary>
        public StorageMutex(string instanceName, string mutexName, BlobSettings mutexStorage, MutexSettings settings)
        {
            if (string.IsNullOrWhiteSpace(instanceName)) throw new ArgumentNullException(nameof(instanceName));
            if (string.IsNullOrWhiteSpace(mutexName)) throw new ArgumentNullException(nameof(mutexName));
            _ = mutexStorage ?? throw new ArgumentNullException(nameof(mutexStorage));
            _ = settings ?? throw new ArgumentNullException(nameof(settings));

            _storage = new AzBlobStorage(mutexStorage);

            MutexID = mutexName;
            Name = $"{MutexID}/mutex";

            string fqdn = Assembly.GetEntryAssembly()?.GetName().Name ?? "Unknown.Assembly";
            InstanceName = $"{mutexName}/{fqdn}.{instanceName}";

            Console.WriteLine(string.Format(CoreMessages.AuditingMutex, InstanceName, settings!.HeartBeatSecondsInterval));

            _settings = settings;

            MutexRegistry.Register(this);
        }


        /// <summary>
        /// Try to apply a lock across all instances.
        /// </summary>
        public Task<bool> TryAcquiredLockAsync(CancellationToken cancellationToken) =>
            TryApplyLockingAsync(true, cancellationToken);


        /// <summary>
        /// Try to release the current lock across all instances.
        /// </summary>
        public Task<bool> TryReleaseLockAsync(CancellationToken cancellationToken) =>
            TryApplyLockingAsync(false, cancellationToken);


        /// <summary>
        /// Ensure that all instances using the mutex are properly locked.
        /// </summary>
        public async Task<bool> AreInstancesLockedAsync(CancellationToken cancellationToken)
        {
            (bool succeeded, List<MutexData> instances) =
                await TryFetchMutexInstancesAsync(cancellationToken);

            if (!succeeded)
                return false;

            var ins = instances.Where(i => (DateTime.UtcNow - i.HeartBeatUtcTime) <= TimeSpan.FromMinutes(_settings.LeaseMinutesExpiration));

            foreach (var item in ins.ToList())
            {
                if (!item.IsLocked)
                    Console.WriteLine(string.Format("{0} is not locked yet", item.Name));
            }

            return ins.All(i => i.IsLocked);
        }


        /// <summary>
        /// Try to apply the new locking state to the persistent file. The current state is 
        /// ignored; even if it already matches the expected value, the persisted file is 
        /// still updated to refresh the heartbeat time.
        /// </summary>
        private async Task<bool> TryApplyLockingAsync(
            bool locked,
            CancellationToken cancellationToken)
        {
            if (!await _locker.WaitAsync(ACQUIRING_LOCKING_WAIT, cancellationToken))
            {
                string state = locked ? CoreMessages.Locked : CoreMessages.Unlocked;
                string output = string.Format(CoreMessages.ApplyingLockingStateTimeout, Name, state);

                if (_lastAlert != output)
                {
                    WriteOutput(output);
                    _lastAlert = output;
                }

                return false;
            }

            try
            {
                // The data is created if it does not exist.
                (_, MutexData? mutex) = await TryReadAsync($"{Name}.json", cancellationToken);
                mutex ??= new(Name); // Create it if not present

                LogTracer tracer = new();
                mutex.Name = Name;
                mutex.HeartBeatUtcTime = DateTime.UtcNow;
                mutex.IsLocked = locked;

                bool result = await TryWriteAsync(Name, mutex, tracer, cancellationToken);

                if (!result)
                    return false;

                // Apply the locking state and wait briefly to ensure all internal workers are
                // aware of the new state.
                _isLocked.Value = locked;

                // The maximum wait time is longer than the interval duration. This accounts
                // for the case where another instance starts its mutex synchronization cycle
                // just 1 ms before the mutex is acquired, plus the time required for processing
                // and writing the file.
                //
                // This delay ensures that all instance mutexes are aware of the new state.
                await Task.Delay(
                    TimeSpan.FromSeconds(_settings.HeartBeatSecondsInterval * 1.5),
                    cancellationToken);

                string state = locked ? CoreMessages.Locked : CoreMessages.Unlocked;
                string output = string.Format(CoreMessages.MutexStateChanged, Name, state);

                if (_lastAlert != output)
                {
                    WriteOutput(output);
                    _lastAlert = output;
                }

                return true;
            }
            finally
            {
                _locker.Release();
            }
        }


        public void RegisterValidator(IStatusValidator validator)
        {
            _ = validator ?? throw new ArgumentNullException(nameof(validator));
            _validators.Add(validator);
        }

        private async Task<bool> SyncMutexSignalAsync(
            bool reset,
            CancellationToken cancellationToken)
        {
            if (!await _locker.WaitAsync(ACQUIRING_LOCKING_WAIT, cancellationToken))
            {
                string output = string.Format(CoreMessages.HeatbartMutexTimeout, Name);

                if (_lastAlert != output)
                {
                    WriteOutput(output);
                    _lastAlert = output;
                }

                return false;
            }

            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                // The data is created if it does not exist.
                (bool readSucceeded, MutexData? mutex) =
                    await TryReadAsync($"{Name}.json", cancellationToken);
                mutex ??= new(Name); // Create it if not present

                LogTracer tracer = new();
                mutex.Name = Name;
                mutex.HeartBeatUtcTime = DateTime.UtcNow;

                if (reset)
                    mutex.IsLocked = false;

                cancellationToken.ThrowIfCancellationRequested();

                bool result = await TryWriteAsync(Name, mutex, tracer, cancellationToken);

                if (!result)
                    return false;

                _isLocked.Value = mutex.IsLocked;
                return true;
            }
            finally
            {
                _locker.Release();
            }
        }


        private async Task<bool> SyncInstanceSignalAsync(
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(InstanceName))
                throw new ArgumentNullException(nameof(InstanceName));

            if (!await _locker.WaitAsync(ACQUIRING_LOCKING_WAIT, cancellationToken))
            {
                string output = string.Format(CoreMessages.HeatbartInstanceMutexTimeout, InstanceName);

                if (_lastAlert != output)
                {
                    WriteOutput(output);
                    _lastAlert = output;
                }

                return false;
            }

            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                (bool readSucceeded, MutexData? mutex) =
                    await TryReadAsync($"{Name}.json", cancellationToken);

                if (!readSucceeded)
                {
                    // If the mutex file cannot be read, consider it locked for safety.
                    string output = string.Format(CoreMessages.FallbackMutextLocked, Name);

                    if (_lastAlert != output)
                    {
                        WriteOutput(output);
                        _lastAlert = output;
                    }

                    _isLocked.Value = true;
                    return true;
                }

                // The data is created if it does not exist
                (_, MutexData? mutexInstance) =
                    await TryReadAsync($"{InstanceName}.json", cancellationToken);

                mutexInstance ??= new(InstanceName);
                mutexInstance.Name = InstanceName;
                mutexInstance.HeartBeatUtcTime = DateTime.UtcNow;
                mutexInstance.IsLocked = mutex!.IsLocked && _validators.All(v => v.CanChangeLockingState(MutexID));

                LogTracer tracer = new();
                cancellationToken.ThrowIfCancellationRequested();

                bool result = await TryWriteAsync(InstanceName, mutexInstance, tracer, cancellationToken);

                if (!result)
                    return false;


                string state = mutexInstance.IsLocked ? CoreMessages.Locked : CoreMessages.Unlocked;
                string ouput = string.Format(CoreMessages.MutexStateChanged, Name, state);

                if (_isLocked.Value != mutexInstance.IsLocked || _lastAlert != ouput)
                {
                    WriteOutput(ouput);
                    _lastAlert = ouput;
                }

                _isLocked.Value = mutexInstance.IsLocked;
                return true;
            }
            finally
            {
                _locker.Release();
            }
        }


        /// <summary>
        /// Fetch all mutex-instances from the storage.
        /// </summary>
        private async Task<(bool Succeeded, List<MutexData> Mutexes)>
            TryFetchMutexInstancesAsync(CancellationToken cancellationToken)
        {
            LogTracer tracer = new();

            List<string>? instances = await _storage.GetPrefixedListAsync(tracer, MutexID, cancellationToken);

            if (instances == null || tracer.HasError)
            {
                WriteOutput(string.Format(CoreMessages.ReadingMutexListError, MutexID));

                if (tracer.HasError)
                    tracer.Logs.ForEach(l => WriteOutput(l.ToString()));

                return (false, []);
            }

            List<MutexData> mutexes = [];

            foreach (string instance in instances)
            {
                (bool succeeded, MutexData? mutex) =
                    await TryReadAsync(instance, cancellationToken);

                if (!succeeded || mutex is null)
                    return (false, []);

                mutexes.Add(mutex);
            }

            return (true, mutexes);
        }


        private async Task<(bool Succeeded, MutexData? Mutex)> TryReadAsync(
            string jsonPath,
            CancellationToken cancellationToken)
        {
            LogTracer tracer = new();

            string? json = await _storage.ReadJsonAsync(tracer, jsonPath, cancellationToken);

            if (tracer.HasError)
            {
                WriteOutput(string.Format(CoreMessages.ReadingMutexError, jsonPath));
                tracer.Logs.ForEach(l => WriteOutput(l.ToString()));
                return (false, null);
            }

            if (json is null)
            {
                WriteOutput(string.Format(CoreMessages.MutexNotFound, jsonPath));
                return (false, null);
            }

            MutexData? mutex = FromJson(json);
            return mutex is not null ? (true, mutex) : (false, null);
        }


        private async Task<bool> TryWriteAsync(string name, MutexData mutex, LogTracer tracer, CancellationToken cancellationToken)
        {
            var result = await _storage.WriteJsonAsync(tracer, name, ToJson(mutex), overwrite: true, cancellationToken);

            if (result is not null && !tracer.HasError)
                return true;

            WriteOutput(string.Format(CoreMessages.WritingMutexError, name));
            tracer.Logs.ForEach(l => WriteOutput(l.ToString()));
            return false;
        }


        /// <summary>
        /// The task is run when the host starts the background service.
        /// </summary>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (_settings.HeartBeatSecondsInterval <= 0)
            {
                throw new InvalidOperationException(
                    string.Format(CoreMessages.GreaterThanZero, nameof(_settings.HeartBeatSecondsInterval)));
            }

            TimeSpan heartbeatInterval = TimeSpan.FromSeconds(_settings.HeartBeatSecondsInterval);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    if (InstanceName is null)
                    {
                        bool synchronized = await SyncMutexSignalAsync(_runFirstTime, stoppingToken);

                        if (synchronized)
                            _runFirstTime = false;
                    }
                    else
                    {
                        await SyncInstanceSignalAsync(stoppingToken);
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    WriteOutput(string.Format(CoreMessages.ErrorException, Name, "Heartbeat"));
                    WriteOutput(ex.Message);
                }


                try
                {
                    await Task.Delay(heartbeatInterval, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }

        private MutexData? FromJson(string json)
        {
            try
            {
                MutexData? data = JsonTool.To<MutexData>(json);

                return data ?? throw new Exception(CoreMessages.DeserializationReturnedNull);
            }
            catch (Exception ex)
            {
                WriteOutput(string.Format(CoreMessages.ErrorException, Name, "FromJson"));
                WriteOutput(ex.Message);

                return null;
            }
        }

        private string ToJson(MutexData data)
        {
            try
            {
                string json = JsonTool.From(data);

                if (string.IsNullOrWhiteSpace(json))
                    throw new Exception(CoreMessages.SerializationReturnedNull);

                return json;
            }
            catch (Exception ex)
            {
                WriteOutput(string.Format(CoreMessages.ErrorException, Name, "ToJson"));
                WriteOutput(ex.Message);

                return null;
            }
        }

        public static void WriteOutput(string text)
        {
            Console.WriteLine($"[{DateTime.Now:dd/MM HH:mm:ss}] {text}");
        }

        public override void Dispose()
        {
            _locker.Dispose();
            _isLocked.Dispose();
            base.Dispose();
        }
    }
}
