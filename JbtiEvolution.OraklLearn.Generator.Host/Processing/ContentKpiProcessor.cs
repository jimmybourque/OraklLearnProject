using JbtiEvolution.OraklLearn.Generator.Books;
using JbtiEvolution.OraklLearn.Inference;
using JbtiEvolution.OraklLearn.Types.Messaging;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Transactions;

namespace JbtiEvolution.OraklLearn.Generator.Host.Processing
{
    [ProcessingTransaction(typeof(ContentKpiTransaction))]
    [ProcessingMessage(typeof(ContentKpiMessageV1))]
    public class ContentKpiProcessor(ContentKpiTransaction transaction, string schema, CancellationToken cancellationToken)
        : MessageProcessorBase<ContentKpiTransaction>(transaction, schema, cancellationToken)
    {
        private ContentKpi? _kpi = null;

        protected override Task<bool> RunAsync(CancellationToken cancellationToken)
        {
            return Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                IInferenceScopes inference = new InferenceScopes(Tracer);

                ContentKpiAnalyser analyser = new(Settings.System, Tracer, inference, Transaction.Language!,
                    cancellationToken);

                if (!analyser.AnalyseContent(Transaction.Content, Transaction.Settings,
                    Transaction.Catalogs, out ContentKpi? kpi))
                    return false;

                _kpi = kpi;
                return true;

            }, cancellationToken);
        }

        protected override void UpdateTransaction(ContentKpiTransaction transaction)
        {
            transaction.Content = Transaction.Content;
            transaction.Settings = Transaction.Settings;
            transaction.Kpi = _kpi;
        }
    }
}


