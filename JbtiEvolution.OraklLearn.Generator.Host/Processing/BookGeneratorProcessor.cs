using JbtiEvolution.OraklLearn.Generator.Books;
using JbtiEvolution.OraklLearn.Generator.Financial;
using JbtiEvolution.OraklLearn.Instance.Core.Mutex;
using JbtiEvolution.OraklLearn.Renderers.Epub;
using JbtiEvolution.OraklLearn.Renderers.Markdown;
using JbtiEvolution.OraklLearn.Renderers.Pdf;
using JbtiEvolution.OraklLearn.Renderers.Pdf.Models;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Messaging;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Transactions;

namespace JbtiEvolution.OraklLearn.Generator.Host.Processing
{
    [RequiredUnlockedDataMutex(ObjectExtensions.Mutex_DataIntegrity)]
    [ProcessingTransaction(typeof(BookGenerationTransaction))]
    [ProcessingMessage(typeof(BookGeneratorMessageV1))]
    public class BookGeneratorProcessor : MessageProcessorBase<BookGenerationTransaction>
    {
        private BookGenerator? _process = null;
        private readonly StyleSettings _styles;
        private readonly LayoutSettings _layout;
        private readonly PdfAppearanceSet _appearance;

        public BookGeneratorProcessor(BookGenerationTransaction transaction, string schema,
            CancellationToken cancellationToken)
            : base(transaction, schema, cancellationToken)
        {
            _appearance = Settings.PdfConverter.Appearances.Where(a => a.IsDefault).FirstOrDefault()
                  ?? throw new Exception(HostMessages.NoDefaultPdfConverterAppearance);

            _styles = new(_appearance.Styles);
            _layout = new(_styles, _appearance.Layout);
        }

        protected override async Task<bool> RunAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            BookMarkdownRender htmlRender = new();
            BookEpub3Render epubRender = new(CatalogStorage, WorkingStorage);
            InferenceScopes inference = new(Tracer);
            IPricingCalculable calculator = new BookCalculator(Tracer, ProfileStorage, Transaction.Settings!, Transaction.UserId);

            MarkdownToPdfConverter pdfGenerator = new MarkdownToPdfConverter(_styles, _layout, Tracer, CatalogStorage);
            pdfGenerator.LogoUrl = _appearance.LogoUrl;

            _process = new(Transaction.Id, ContentTypeProcessing.All,
                Transaction.Created!, Transaction.UserId, null,
                Settings.System, Transaction.Settings!, Tracer,
                inference, htmlRender, epubRender, calculator, pdfGenerator,
                CatalogStorage, WorkingStorage, TracingStorage, CancellationToken);

            // Read parameters
            var settings = Settings.System.ProcessorSettings.Where(proc => proc.Key == GetType().Name).FirstOrDefault();
            _process.MaxExternalReferences = ParameterReader.GetIntParameter(settings!.Parameters, "MaximumExternalReferences");

            // >> Generate the book
            await _process.ProcessAsync(_process.DataContext.TransactionId);

            bool succeeded = _process.DataContext.State == States.Completed;

            return succeeded;
        }

        protected override void UpdateTransaction(BookGenerationTransaction transaction)
        {
            transaction.Settings = Transaction.Settings;
            transaction.Books = BookTracer.ImmuableBooks;

            if (_process?.DataContext == null)
                return;

            transaction.State = _process!.DataContext.State;
            transaction.InitialMDBookReference = _process.DataContext.State == States.Completed ? _process.DataContext.InitialMDBookReference?.Id : null;
            transaction.ReleasedMDBookReference = _process.DataContext.State == States.Completed ? _process.DataContext.ReleasedMDBookReference?.Id : null;
            transaction.Title = _process.DataContext.BookTitle;
        }
    }
}


