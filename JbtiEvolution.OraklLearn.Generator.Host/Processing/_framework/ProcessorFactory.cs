using JbtiEvolution.OraklLearn.Connectors.AzureBlob;
using JbtiEvolution.OraklLearn.Instance.Core.Mutex;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Messaging;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using JbtiEvolution.OraklLearn.Types.Transactions;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace JbtiEvolution.OraklLearn.Generator.Host.Processing
{
    public class ProcessorFactory : ITracable
    {
        private readonly AzBlobStorage _tracingStorage = new(new(Settings.TracingStorage.AccountName,
                Settings.TracingStorage.ContainerName, Settings.TracingStorage.AccessKey));

        private bool _hasError = false;
        public bool HasError { get { lock (this) { return _hasError; } } }


        /// <summary>
        /// Returns false if the processor requires a precondition that is not satisfied.
        /// </summary>
        public bool CanProcess(string schema, out List<string> relatedMutexes, out string? message)
        {
            var registrations = ProcessorRegistry.ProcessorBySchema[schema] ??
                throw new Exception($"Transaction schema not supported: {schema}");

            // If the processor requires access to protected resources guarded by
            // mutexes, those mutexes must be released before processing the transaction.
            List<string> locked = [];

            foreach (string mutexName in registrations.MutexRestrictions)
            {
                StorageMutex? mutex = MutexRegistry.GetMutex(mutexName) ??
                    throw new InvalidOperationException(string.Format(HostMessages.RequiredMutexNotRegistered, mutexName, schema));

                if (mutex.IsLocked)
                    locked.Add(mutexName);
            }

            relatedMutexes = registrations.MutexRestrictions;

            if (locked?.Count > 0)
            {
                message = string.Empty;

                foreach (string name in locked)
                    message = message + " " + string.Format(HostMessages.CantProcessBecauseMutex, schema, name);

                message = message.Trim();
                return false;
            }

            message = null;
            return true;
        }


        /// <summary>
        /// Get the processor for the specified schema and JSON message.
        /// </summary>
        internal IMessageProcessor GetProcessor(string schema, string json, CancellationToken cancellationToken)
        {
            var registration = ProcessorRegistry.ProcessorBySchema[schema] ??
                throw new Exception($"Transaction schema not supported: {schema}");


            // Invoke the method FromTransaction to get transaction instance.
            MethodInfo method = typeof(ProcessorFactory)
                .GetMethod(nameof(FromTransaction), BindingFlags.NonPublic | BindingFlags.Instance)!;

            MethodInfo genericMethod = method!.MakeGenericMethod(registration.MessageType, registration.TransactionType);
            var transaction = genericMethod.Invoke(this, new object[] { json });


            // Instantiate the processor
            return (IMessageProcessor)Activator.CreateInstance(registration.ProcessorType, transaction, schema, cancellationToken)!;
        }


        public void TraceEvent(Severity severity, int code, string text, string? taskId = null)
        {
            if (severity == Severity.Error)
                lock (this)
                    _hasError = true;

            Console.WriteLine($"TraceEvent={severity} Message={code},{text}");
        }


        /// <summary>
        /// Load the transaction from the JSON message and validate its authenticity.
        /// </summary>
        private TRANSACTION FromTransaction<MESSAGE, TRANSACTION>(string json)
            where MESSAGE : StructureMessage
            where TRANSACTION : TransactionBase
        {
            MESSAGE message = JsonTool.To<MESSAGE>(json)!;
            Console.WriteLine($"Preparing the message: {json}");

            TRANSACTION transaction = LoadBuildGeneratorTransaction<TRANSACTION>(message.TransactionId, message.HashDat, message.HashAlg);

            Console.WriteLine($"Transaction loaded and validated: {transaction.Id}");
            return transaction;
        }


        /// <summary>
        /// Load the transaction information and validate its authenticity with the hash.
        /// </summary>
        /// <param name="transactionId">Transaction ID</param>
        /// <param name="hashDat">Hash to validate</param>
        /// <param name="hashAlg">Algorithm used for the hash</param>
        private T LoadBuildGeneratorTransaction<T>(Guid transactionId, string hashDat, string hashAlg)
        {
            using Stream stream = _tracingStorage.ReadStream(this, $"{transactionId}.json");
            using MemoryStream ms = new();

            stream.CopyTo(ms);
            ms.Position = 0;
            byte[] buffer = ms.ToArray();

            // Calculate the signature
            byte[] sigByt = SHA256.HashData(buffer);
            string signature = BitConverter.ToString(sigByt).Replace("-", "").ToLowerInvariant();

            if (signature != hashDat)
                throw new Exception($"Invalid SHA-256 signature for the transaction: {transactionId}");

            // Retrieve and compare the signature
            string json = Encoding.UTF8.GetString(buffer);
            return JsonTool.To<T>(json)!;
        }

        public void TraceAI(Severity severity, string request, string rawResponse, string? prettyReponse)
        {
            // Unused!
        }

        public void TraceBook(Book book)
        {
            // Unused!
        }
    }
}
