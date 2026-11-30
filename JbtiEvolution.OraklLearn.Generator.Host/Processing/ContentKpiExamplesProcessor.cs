using JbtiEvolution.OraklLearn.Generator.Books;
using JbtiEvolution.OraklLearn.Inference;
using JbtiEvolution.OraklLearn.Types.Messaging;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Transactions;

namespace JbtiEvolution.OraklLearn.Generator.Host.Processing
{
    [ProcessingTransaction(typeof(ContentKpiExamplesTransaction))]
    [ProcessingMessage(typeof(ContentKpiExamplesMessageV1))]
    public class ContentKpiExamplesProcessor(ContentKpiExamplesTransaction transaction, string schema, CancellationToken cancellationToken)
        : MessageProcessorBase<ContentKpiExamplesTransaction>(transaction, schema, cancellationToken)
    {
        private ContentKpiExample[]? _examples;

        protected override Task<bool> RunAsync(CancellationToken cancellationToken)
        {
            return Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                IInferenceScopes inference = new InferenceScopes(Tracer);

                ContentKpiAnalyser analyser = new(Settings.System, Tracer, inference, Transaction.Language!,
                    cancellationToken);

                if (!analyser.FindExamples(Transaction.Content, Transaction.Measure, out ContentKpiExample[]? examples))
                    return false;

                _examples = examples;
                return true;

            }, cancellationToken);
        }

        protected override void UpdateTransaction(ContentKpiExamplesTransaction transaction)
        {
            transaction.Content = Transaction.Content;
            transaction.Measure = Transaction.Measure;
            transaction.Examples = _examples!;
        }
    }
}

