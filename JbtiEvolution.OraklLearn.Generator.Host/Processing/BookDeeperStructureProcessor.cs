using JbtiEvolution.OraklLearn.Generator.Books;
using JbtiEvolution.OraklLearn.Inference;
using JbtiEvolution.OraklLearn.Instance.Core.Mutex;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Messaging;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Transactions;

namespace JbtiEvolution.OraklLearn.Generator.Host.Processing
{
    [RequiredUnlockedDataMutex(ObjectExtensions.Mutex_DataIntegrity)]
    [ProcessingTransaction(typeof(BookDeeperStructureTransaction))]
    [ProcessingMessage(typeof(BookDeeperStructureMessageV1))]
    public class BookDeeperStructureProcessor(BookDeeperStructureTransaction transaction, string schema,
        CancellationToken cancellationToken)
        : MessageProcessorBase<BookDeeperStructureTransaction>(transaction, schema, cancellationToken)
    {
        protected override Task<bool> RunAsync(CancellationToken cancellationToken)
        {
            return Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                IInferenceScopes inference = new InferenceScopes(Tracer);

                BookStructureBuilder process = new(Tracer, Settings.System, TracingStorage, ProfileStorage,
                    inference, Transaction.UserId, cancellationToken);
                process.BuildDeeper(Transaction);

                return process.State == States.Completed;

            }, cancellationToken);
        }

        protected override void UpdateTransaction(BookDeeperStructureTransaction transaction)
        {
            transaction.Settings = Transaction.Settings;
            transaction.Subject = Transaction.Subject;
            transaction.Keywords = Transaction.Keywords;
            transaction.Structure = Transaction.Structure;
        }
    }
}


