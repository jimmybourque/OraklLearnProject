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
    [ProcessingTransaction(typeof(BookRegenerationTransaction))]
    [ProcessingMessage(typeof(BookRegeneratorMessageV1))]
    public class BookRegeneratorProcessor : MessageProcessorBase<BookRegenerationTransaction>
    {
        private BookGenerator? _process = null;
        private readonly StyleSettings _styles;
        private readonly LayoutSettings _layout;
        private readonly PdfAppearanceSet _appearance;

        public BookRegeneratorProcessor(BookRegenerationTransaction transaction, string schema, CancellationToken cancellationToken)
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

            BookSettings bookSettings = new()
            {
                Language = Transaction!.Language!,
                ChapterImageEnabled = Transaction.Settings!.ChapterImageEnabled,
                BookImageEnabled = Transaction.Settings.BookImageEnabled,
                AudioEnabled = Transaction.Settings.AudioEnabled,
                Voice = Transaction.Settings.Voice,
                SourceEnabled = Transaction.Settings.SourceEnabled,
                QuizEnabled = Transaction.Settings.QuizEnabled,
                Verbosity = 2, // Default is 2 when regenerating multimedia
                PresentedInvoice = Transaction.Settings.PresentedInvoice,
                Sections = [.. Transaction.UserDefinedBook!.Sections
                .Skip(1)
                .Take(Transaction.UserDefinedBook.Sections.Count - 2)
                .Select(s => new RequestBookStructureSection()
                    {
                        Title = s.Title,
                        Chapters = [.. s.Chapters.Select(c => new RequestBookStructureChapter() { Title = c.Title })]
                    })]
            };


            BookMarkdownRender htmlRender = new();
            BookEpub3Render epubRender = new(CatalogStorage, WorkingStorage);
            InferenceScopes inference = new(Tracer);

            BookCalculator calculator = new(Tracer, ProfileStorage, bookSettings, Transaction.UserId);
            calculator.TextEnabled = false;

            MarkdownToPdfConverter pdfGenerator = new(_styles, _layout, Tracer, CatalogStorage);
            pdfGenerator.LogoUrl = _appearance.LogoUrl;

            _process = new(Transaction.Id, ContentTypeProcessing.AudioVisual,
                Transaction.Created!, Transaction.UserId, Transaction.UserDefinedBook,
                Settings.System, bookSettings, Tracer,
                inference, htmlRender, epubRender, calculator, pdfGenerator,
                CatalogStorage, WorkingStorage, TracingStorage, CancellationToken);

            // Read parameters
            var settings = Settings.System.ProcessorSettings.Where(proc => proc.Key == GetType().Name).FirstOrDefault();
            _process.MaxExternalReferences = ParameterReader.GetIntParameter(settings!.Parameters, "MaximumExternalReferences");

            await _process.ProcessAsync(_process.DataContext.TransactionId);

            return _process.DataContext.State == States.Completed;
        }

        protected override void UpdateTransaction(BookRegenerationTransaction transaction)
        {
            transaction.Settings = Transaction.Settings;
            transaction.Language = Transaction.Language;
            transaction.UserDefinedBook = BookTracer.ImmuableBooks?.LastOrDefault()?.Book;

            if (_process?.DataContext == null)
                return;

            transaction.State = _process!.DataContext.State;
        }
    }
}


