using JbtiEvolution.OraklLearn.Generator.Books;
using JbtiEvolution.OraklLearn.Inference;
using JbtiEvolution.OraklLearn.Types.Messaging;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Transactions;

namespace JbtiEvolution.OraklLearn.Generator.Host.Processing
{
    [ProcessingTransaction(typeof(BookStructureTransaction))]
    [ProcessingMessage(typeof(BookStructureMessageV1))]
    public class BookStructureProcessor(BookStructureTransaction transaction, string schema, CancellationToken cancellationToken)
        : MessageProcessorBase<BookStructureTransaction>(transaction, schema, cancellationToken)
    {
        protected override Task<bool> RunAsync(CancellationToken cancellationToken)
        {
            return Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                IInferenceScopes inference = new InferenceScopes(Tracer);

                BookStructureBuilder process = new(Tracer, Settings.System, TracingStorage, ProfileStorage,
                    inference, Transaction.UserId, cancellationToken);
                process.Build(Transaction);

                return process.State == States.Completed;

            }, cancellationToken);
        }

        protected override void UpdateTransaction(BookStructureTransaction transaction)
        {
            transaction.Settings = Transaction.Settings;
            transaction.Structure = Transaction.Structure;
        }
    }
}


