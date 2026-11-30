using JbtiEvolution.OraklLearn.Generator.Books;
using JbtiEvolution.OraklLearn.Inference;
using JbtiEvolution.OraklLearn.Types.Messaging;
using JbtiEvolution.OraklLearn.Types.Transactions;

namespace JbtiEvolution.OraklLearn.Generator.Host.Processing
{
    [ProcessingTransaction(typeof(ContentTunerTransaction))]
    [ProcessingMessage(typeof(ContentTunerMessageV1))]
    public class ContentTunerProcessor(ContentTunerTransaction transaction, string schema, CancellationToken cancellationToken)
        : MessageProcessorBase<ContentTunerTransaction>(transaction, schema, cancellationToken)
    {
        private string? _tunedContent = null;
        private List<string> _history = [];

        protected override Task<bool> RunAsync(CancellationToken cancellationToken)
        {
            return Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                IInferenceScopes inference = new InferenceScopes(Tracer);

                ContentTuner tuner = new(Settings.System, Tracer, inference, cancellationToken);

                if (!tuner.Tune(Transaction.Content, Transaction.Settings))
                    return false;

                _history = tuner.History;
                _tunedContent = tuner.TunedContent;
                return true;

            }, cancellationToken);
        }

        protected override void UpdateTransaction(ContentTunerTransaction transaction)
        {
            transaction.History = _history;
            transaction.Content = Transaction.Content;
            transaction.TunedContent = _tunedContent;
            transaction.Settings = Transaction.Settings;
        }
    }
}


