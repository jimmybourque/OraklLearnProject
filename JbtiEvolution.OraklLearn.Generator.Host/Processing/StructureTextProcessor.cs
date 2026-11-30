using JbtiEvolution.OraklLearn.Generator.Books;
using JbtiEvolution.OraklLearn.Inference;
using JbtiEvolution.OraklLearn.Types.Messaging;
using JbtiEvolution.OraklLearn.Types.Transactions;

namespace JbtiEvolution.OraklLearn.Generator.Host.Processing
{
    [ProcessingTransaction(typeof(StructureTextTransaction))]
    [ProcessingMessage(typeof(StructureTextMessageV1))]
    public class StructureTextProcessor(StructureTextTransaction transaction, string schema, CancellationToken cancellationToken)
        : MessageProcessorBase<StructureTextTransaction>(transaction, schema, cancellationToken)
    {
        private string? _structuredContent = null;

        protected override Task<bool> RunAsync(CancellationToken cancellationToken)
        {
            return Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                IInferenceScopes inference = new InferenceScopes(Tracer);

                TextRefactor refactor = new(Settings.System, Tracer, inference, Transaction.Language!,
                    cancellationToken);

                if (!refactor.Refactor(Transaction.Content, Transaction.Layout))
                    return false;

                _structuredContent = refactor.StructuredText;
                return true;

            }, cancellationToken);
        }

        protected override void UpdateTransaction(StructureTextTransaction transaction)
        {
            transaction.Content = Transaction.Content;
            transaction.StructuredContent = _structuredContent;
        }
    }
}


