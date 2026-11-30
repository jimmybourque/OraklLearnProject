using JbtiEvolution.OraklLearn.Generator.Books;
using JbtiEvolution.OraklLearn.Inference;
using JbtiEvolution.OraklLearn.Types.Messaging;
using JbtiEvolution.OraklLearn.Types.Transactions;

namespace JbtiEvolution.OraklLearn.Generator.Host.Processing
{
    [ProcessingTransaction(typeof(ContentWriterTransaction))]
    [ProcessingMessage(typeof(ContentWriterMessageV1))]
    public class ContentWriterProcessor : MessageProcessorBase<ContentWriterTransaction>
    {
        private AiTextWriter? _writer = null;

        public ContentWriterProcessor(ContentWriterTransaction transaction, string schema, CancellationToken cancellationToken)
            : base(transaction, schema, cancellationToken)
        {

        }


        protected override Task<bool> RunAsync(CancellationToken cancellationToken)
        {
            return Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                IInferenceScopes inference = new InferenceScopes(Tracer);

                // Read parameters
                var settings = Settings.System.ProcessorSettings.Where(proc => proc.Key == GetType().Name).FirstOrDefault();
                int minimumChapterCount = ParameterReader.GetIntParameter(settings!.Parameters, "MinimumChapterCount");
                decimal minimumSuccessRate = ParameterReader.GetDecimalParameter(settings.Parameters, "MinimumSuccessRate");
                int maximumExternalReferences = ParameterReader.GetIntParameter(settings.Parameters, "MaximumExternalReferences");

                _ = Transaction.Settings ?? throw new ArgumentNullException(nameof(Transaction.Settings));
                _ = Transaction.Book ?? throw new ArgumentNullException(nameof(Transaction.Book));

                _writer = new(Settings.System, Tracer, inference, Transaction.Settings.Language,
                    minimumChapterCount, minimumSuccessRate, maximumExternalReferences, CancellationToken);

                if (!_writer.CanProcess(Transaction.Settings, Transaction.Book))
                    return false;

                return true;

            }, cancellationToken);
        }

        protected override void UpdateTransaction(ContentWriterTransaction transaction)
        {
            transaction.WrittenContent = _writer?.Content;
            transaction.WrittenTitle = _writer?.Title;
            transaction.WrittenTags = _writer?.Keywords;
            transaction.WrittenExternalReferences = _writer?.ExternalReferences;
            transaction.Book = Transaction.Book;
            transaction.Settings = Transaction.Settings;
        }
    }
}


