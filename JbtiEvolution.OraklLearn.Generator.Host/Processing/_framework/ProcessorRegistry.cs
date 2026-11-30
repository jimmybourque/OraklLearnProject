using JbtiEvolution.OraklLearn.Instance.Core.Mutex;
using JbtiEvolution.OraklLearn.Types.Messaging;
using JbtiEvolution.OraklLearn.Types.Transactions;
using System.Reflection;

namespace JbtiEvolution.OraklLearn.Generator.Host.Processing
{

    public static class ProcessorRegistry
    {
        // SCHEMA -> ProcessorInfo
        public static Dictionary<string, SchemaClassMap> ProcessorBySchema { get; } = [];


        /// <summary>
        /// Factory constructor that scans the assembly for message processors and 
        /// registers them. Check that each processor has the required attributes 
        /// and that the SCHEMA is unique across all processors.
        /// </summary>
        static ProcessorRegistry()
        {
            var schemasEncountered = new HashSet<string>();
            var transactionTypesEncountered = new HashSet<Type>();
            var messageTypesEncountered = new HashSet<Type>();

            var processors = Assembly.GetExecutingAssembly().GetTypes()
                .Where(t => !t.IsAbstract)
                .Where(t => t.BaseType != null && IsSubclassOfRawGeneric(typeof(MessageProcessorBase<>), t))
                .ToList();


            foreach (var processorType in processors)
            {
                // Attribut Transaction
                var trsAttr = processorType.GetCustomAttribute<ProcessingTransactionAttribute>();
                if (trsAttr == null)
                    throw new Exception($"Processor {processorType.FullName} missing ProcessingTransactionAttribute.");

                if (!typeof(TransactionBase).IsAssignableFrom(trsAttr.TransactionType))
                    throw new Exception($"Type {trsAttr.TransactionType.FullName} in ProcessingTransactionAttribute must derive from TransactionBase.");


                // Attribut Message
                var msgAttr = processorType.GetCustomAttribute<ProcessingMessageAttribute>();
                if (msgAttr == null)
                    throw new Exception($"Processor {processorType.FullName} missing ProcessingMessageAttribute.");

                if (!typeof(StructureMessage).IsAssignableFrom(msgAttr.MessageType))
                    throw new Exception($"Type {msgAttr.MessageType.FullName} in ProcessingMessageAttribute must derive from StructureMessage.");


                // Check for duplicate TransactionType
                if (transactionTypesEncountered.Contains(trsAttr.TransactionType))
                    throw new Exception($"TransactionType {trsAttr.TransactionType.FullName} is already used in another processor.");


                // Check for duplicate MessageType
                if (messageTypesEncountered.Contains(msgAttr.MessageType))
                    throw new Exception($"MessageType {msgAttr.MessageType.FullName} is already used in another processor.");


                // Be sure SCHEMA is defined in the transaction type
                var schemaField = trsAttr.TransactionType.GetField("SCHEMA", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);

                if (schemaField == null || schemaField.FieldType != typeof(string))
                    throw new Exception($"Transaction type {trsAttr.TransactionType.FullName} must have a public static string constant SCHEMA.");


                var schemaValue = schemaField.GetRawConstantValue() as string;

                if (string.IsNullOrWhiteSpace(schemaValue))
                    throw new Exception($"The SCHEMA constant in transaction {trsAttr.TransactionType.FullName} must not be null or empty.");


                // Conflicting SCHEMA definition
                if (schemasEncountered.Contains(schemaValue))
                    throw new Exception($"The SCHEMA value '{schemaValue}' is already used.");


                // Check whether the processor requires the data-integrity mutex to be unlocked
                var mutex = processorType.GetCustomAttributes<RequiredUnlockedDataMutexAttribute>();


                // All checks passed, add to encountered sets
                schemasEncountered.Add(schemaValue);
                transactionTypesEncountered.Add(trsAttr.TransactionType);
                messageTypesEncountered.Add(msgAttr.MessageType);

                SchemaClassMap map = new()
                {
                    ProcessorType = processorType,
                    TransactionType = trsAttr.TransactionType,
                    MessageType = msgAttr.MessageType
                };

                if (mutex.Any())
                    map.MutexRestrictions.AddRange(mutex.Select(m => m.Name));

                ProcessorBySchema.Add(schemaValue, map);
            }
        }


        /// <summary>
        /// Check if the type is a subclass of a raw generic type.
        /// </summary>
        private static bool IsSubclassOfRawGeneric(Type generic, Type toCheck)
        {
            while (toCheck != null && toCheck != typeof(object))
            {
                var cur = toCheck.IsGenericType ? toCheck.GetGenericTypeDefinition() : toCheck;

                if (generic == cur)
                    return true;

                toCheck = toCheck.BaseType!;
            }

            return false;
        }
    }
}
