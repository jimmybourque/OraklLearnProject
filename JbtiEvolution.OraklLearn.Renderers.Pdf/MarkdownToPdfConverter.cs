using JbtiEvolution.OraklLearn.Connectors.AzureBlob;
using JbtiEvolution.OraklLearn.Renderers.Pdf.Models;
using JbtiEvolution.OraklLearn.Renderers.Pdf.Rendering;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Rendering;
using JbtiEvolution.OraklLearn.Types.Tracing;
using Markdig;
using Markdig.Extensions.Tables;
using Markdig.Syntax;
using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;
using System.Text;
using System.Text.RegularExpressions;

namespace JbtiEvolution.OraklLearn.Renderers.Pdf
{
    public class MarkdownToPdfConverter : IPage, IBlockRendering, IBookRenderable
    {
        private readonly DataContext _dataContext = new();
        private readonly StyleSettings _styles;
        private readonly LayoutSettings _layout;
        private readonly ITracable _tracer;
        private readonly AzBlobStorage _storage;

        public PdfDocument Pdf { get; private set; }
        public PdfPage Page { get; private set; }
        public int PageIndex { get; private set; } = 0;
        public XGraphics Graphic { get; private set; }
        public double AxisX { get; set; }
        public double AxisY { get; set; }
        public string FileExtension { get; } = ObjectExtensions.ReleasedPdf;
        public string ContentType { get; } = "application/pdf";

        public int TocEnabledAt { get; private set; } = -1; // Page index where to insert the TOC
        public List<int> PageNumbers { get; } = [];

        public string LogoUrl
        {
            get { return _dataContext.LogoUrl; }
            set { _dataContext.LogoUrl = value; }
        }

        public MarkdownToPdfConverter(StyleSettings styles, LayoutSettings layout, ITracable tracer, AzBlobStorage storage)
        {
            _styles = styles ?? throw new ArgumentNullException(nameof(styles));
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _tracer = tracer ?? throw new ArgumentNullException(nameof(tracer));
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));

            AxisX = _layout.MarginLeft;
            AxisY = _layout.MarginTop;

            Pdf = new PdfDocument();
            Page = Pdf.AddPage();
            Graphic = XGraphics.FromPdfPage(Page);
        }

        public byte[] RenderOutput(Guid jobId, Book book)
        {
            try
            {
                _tracer.TraceEvent(Severity.Information, PdfCodes.RenderingPdf, PdfMessages.RenderingPdf);

                _dataContext.Book = book ?? throw new ArgumentNullException(nameof(book));
                _dataContext.Markdown = WriteMarkdown(_dataContext.Book);

                PageIndex = 0;

                var pipeline = new MarkdownPipelineBuilder()
                    .UseAdvancedExtensions()
                    .UsePipeTables()
                    .Build();

                var document = Markdown.Parse(_dataContext.Markdown, pipeline);

                foreach (var block in document)
                    DrawBlock(block);

                if (_tracer.HasError)
                    return null;

                if (TocEnabledAt != -1)
                    new TableOfContentRender(_layout, this, _dataContext, _styles).Render();

                using (MemoryStream stream = new())
                {
                    Pdf.Save(stream);
                    stream.Position = 0;

                    _tracer.TraceEvent(Severity.Information, PdfCodes.RenderingPdfCompleted, PdfMessages.RenderingPdfCompleted);
                    return stream.ToArray();
                }
            }
            catch (Exception ex)
            {
                _tracer.TraceEvent(Severity.Error, PdfCodes.PdfRenderingException, PdfMessages.PdfRenderingException);
                _tracer.TraceEvent(Severity.Error, PdfCodes.PdfRenderingException, ex.Message);
                return null;
            }
        }


        /// <summary>
        /// Creates a new page in the PDF document.
        /// Returns the page index of the newly created page.
        /// </summary>
        public int NewPage(bool addFooter = true, bool addIndex = false, int? insertAt = null)
        {
            if (insertAt.HasValue)
            {
                if (insertAt.Value < 0 || insertAt.Value > Pdf.PageCount)
                    throw new ArgumentOutOfRangeException(nameof(insertAt), PdfMessages.PageOutOfRange);

                Pdf.InsertPage(insertAt.Value);
                Page = Pdf.Pages[insertAt.Value];
                PageIndex = insertAt.Value;
            }
            else
            {
                Page = Pdf.AddPage();
                PageIndex++;
            }

            AxisX = _layout.MarginLeft;
            AxisY = _layout.MarginTop;

            Graphic.Dispose();
            Graphic = XGraphics.FromPdfPage(Page);
            AxisY = 40;

            if (addIndex)
                PageNumbers.Add(PageIndex);

            if (addFooter)
                AddFooter();

            return PageIndex;
        }

        public void AddFooter()
        {
            double headHeight = _styles.FontFooterTitle.Size + 5;

            if (!string.IsNullOrEmpty(_dataContext.Book.Title))
                Graphic.DrawString(_dataContext.Book.Title, _styles.FontFooterTitle, XBrushes.Black,
                    new XRect(_layout.MarginLeft, Page.Height - _layout.MarginBottom + 10 - headHeight, Page.Width - _layout.MarginRight, 40), XStringFormats.CenterLeft);

            headHeight = _styles.FontFooterPageNo.Size + 5;
            Graphic.DrawString(PageIndex.ToString(), _styles.FontFooterPageNo, XBrushes.Black,
                new XRect(_layout.MarginLeft, Page.Height - _layout.MarginBottom + 10 - headHeight,
                Page.Width - _layout.MarginLeft - _layout.MarginRight, 40), XStringFormats.CenterRight);
        }

        public int CheckPageBreak(double addHeight = -1, int? currentPageIndex = null)
        {
            if (addHeight < 0)
                addHeight = _layout.LineHeight;

            if (AxisY + addHeight > Page.Height - _layout.MarginBottom)
            {
                PageIndex = NewPage(true, false, currentPageIndex + 1);
                return PageIndex;
            }

            return PageIndex;
        }

        public bool PreCheckPageBreak(double addHeight = -1)
        {
            if (addHeight < 0)
                addHeight = _layout.LineHeight;

            return (AxisY + addHeight > Page.Height - _layout.MarginBottom);
        }

        public void DrawBlock(Block block)
        {
            // Get the section title according to the book language
            var backup = Thread.CurrentThread.CurrentUICulture;
            Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo(_dataContext.Book.Language);
            string introductionTitle = PdfMessages.Introduction.ToUpper();
            string conclusionTitle = PdfMessages.Conclusion.ToUpper();
            Thread.CurrentThread.CurrentUICulture = backup;


            if (block is HeadingBlock heading)
                new HeadingBlockRender(_layout, this, _styles).Render(heading);
            else if (block is ParagraphBlock para)
                new ParagraphRender(_layout, this, _styles).Render(para);
            else if (block is ListBlock lb)
                new ListRender(_layout, this, _styles, this).Render(lb);
            else if (block is QuoteBlock quote)
                new QuoteRender(_layout, this, this).Render(quote);
            else if (block is FencedCodeBlock code)
                new CodeBlockRender(_layout, this, _styles).Render(code);
            else if (block is CodeBlock indentedCode)
                new IndentedCodeRender(_layout, this, _styles).Render(indentedCode);
            else if (block is Table table)
                new TableRender(_layout, this, _styles).Render(table);
            else if (block is ThematicBreakBlock)
                new HorizontalLineRender(_layout, this).Render();
            else if (block is HtmlBlock htmlBlock)
            {
                if (htmlBlock.TryGetValueFromTag("PAGE_BREAK", out string? _))
                    NewPage();
                else if (htmlBlock.TryGetValueFromTag("PAGE_BREAK_WITH_REF", out string? _))
                    NewPage(true, true);
                else if (htmlBlock.TryGetValueFromTag("COVERPAGE", out string? _))
                    new CoverPageRender(_layout, this, _dataContext, _styles, _storage, _tracer).Render();
                else if (htmlBlock.TryGetValueFromTag("SECTION", out string? value))
                    new SectionPageRender(this, _styles).Render(value!);
                else if (htmlBlock.TryGetValueFromTag("CHAPTER", out value))
                    new ChapterHeaderRender(_layout, this, _styles, _storage, _tracer).Render(value!);
                else if (htmlBlock.TryGetValueFromTag("REFERENCES", out value))
                    new ReferencesRender(_layout, this, _styles).Render(value!);
                else if (htmlBlock.TryGetValueFromTag("INTRODUCTION", out _))
                    new SummaryRender(_layout, this, _styles).Render(introductionTitle);
                else if (htmlBlock.TryGetValueFromTag("CONCLUSION", out _))
                    new SummaryRender(_layout, this, _styles).Render(conclusionTitle);
                else if (htmlBlock.TryGetValueFromTag("TABLEOFCONTENT", out _))
                    TocEnabledAt = Pdf.PageCount; // Will be processed at the end when all page numbers will be known
                else if (htmlBlock.TryGetValueFromTag("TERMINOLOGIES", out _))
                    new TermsRender(_layout, this, _dataContext, _styles).Render();
                else if (htmlBlock.TryGetValueFromTag("QUIZ", out value))
                    new QuizRender(_layout, this, _dataContext, _styles).Render(value);
                else if (htmlBlock.TryGetValueFromTag("QUIZ_ANSWERS", out _))
                    new QuizAnswersRender(_layout, this, _dataContext, _styles).Render();
            }
        }

        /// <summary>
        /// Writes the book content in Markdown format, using special tags for sections, chapters, and references.
        /// </summary>
        private string WriteMarkdown(Book book)
        {
            StringBuilder sb = new();

            sb.AppendLine("<!--__COVERPAGE__-->");
            sb.AppendLine();

            sb.AppendLine("<!--__TABLEOFCONTENT__-->");
            sb.AppendLine();

            AppendLegalNotice(book, sb);

            for (int isection = 0; isection < book.Sections.Count; isection++)
            {
                var section = book.Sections[isection];

                bool isIntroduction = isection == 0;
                bool isConclusion = isection == book.Sections.Count - 1;
                bool areChapters = !isIntroduction && !isConclusion;

                if (areChapters)
                {
                    sb.AppendLine($"<!--__SECTION__{section.Title}-->");
                    sb.AppendLine();
                }

                WriteChapterMarkdown(sb, section, isIntroduction, isConclusion, areChapters);

                if (areChapters && section.Quiz?.Questions?.Count > 0)
                    sb.AppendLine($"<!--__QUIZ__section={isection}-->");
            }

            if (_dataContext.Acronyms.Count > 0)
                sb.AppendLine("<!--__TERMINOLOGIES__-->");

            if (book.Sections.Any(s => s.Quiz?.Questions?.Count > 0))
                sb.AppendLine($"<!--__QUIZ_ANSWERS__-->");

            return sb.ToString();
        }

        private void WriteChapterMarkdown(StringBuilder sb, Section section, bool isIntroduction, bool isConclusion, bool areChapters)
        {
            for (int ichapter = 0; ichapter < section.Chapters.Count; ichapter++)
            {
                var chapter = section.Chapters[ichapter];

                StringBuilder sbchp = new();

                if (isIntroduction)
                    sbchp.AppendLine("<!--__INTRODUCTION__-->");
                else if (isConclusion)
                    sbchp.AppendLine("<!--__CONCLUSION__-->");
                else
                {
                    sbchp.AppendLine("<!--__CHAPTER__\\");

                    if (!string.IsNullOrWhiteSpace(chapter.ImageUri?.Uri))
                        sbchp.AppendLine($"image={chapter.ImageUri?.Uri}");

                    sbchp.AppendLine($"chapter={chapter.Title}");
                    sbchp.AppendLine($"chapterNo={chapter.Index}");
                    sbchp.AppendLine($"section={section.Title}");
                    sbchp.AppendLine($"-->");
                }

                sb.AppendLine(sbchp.ToString());
                sb.AppendLine();

                if (!string.IsNullOrWhiteSpace(chapter.Content))
                {
                    sb.AppendLine(SanitizeText(chapter.Content));
                    sb.AppendLine();
                }

                if (areChapters)
                    WriteExternalReferencesMarkdown(sb, chapter);
            }
        }

        private static void WriteExternalReferencesMarkdown(StringBuilder sb, Chapter chapter)
        {
            if (chapter.ExternalReferences?.Length > 0)
            {
                int index = 0;

                StringBuilder sbref = new();
                sbref.AppendLine("<!--__REFERENCES__");

                chapter.ExternalReferences.ToList().ForEach(extref =>
                {
                    index++;

                    extref.Authors?.ForEach(author => sbref.AppendLine($"{index}_author={author}"));

                    if (!string.IsNullOrWhiteSpace(extref.Title))
                        sbref.AppendLine($"{index}_title={extref.Title}");

                    if (!string.IsNullOrWhiteSpace(extref.ParutionDate))
                        sbref.AppendLine($"{index}_parutiondate={extref.ParutionDate}");

                    if (!string.IsNullOrWhiteSpace(extref.Publisher))
                        sbref.AppendLine($"{index}_publisher={extref.Publisher}");

                    if (!string.IsNullOrWhiteSpace(extref.Kind))
                        sbref.AppendLine($"{index}_kind={extref.Kind}");
                });

                sbref.AppendLine("-->");

                sb.AppendLine(sbref.ToString());
                sb.AppendLine();
            }
        }

        private static void AppendLegalNotice(Book book, StringBuilder sb)
        {
            sb.AppendLine("<!--__PAGE_BREAK_WITH_REF__-->");

            // Add legal notice in the book's language
            var backup = Thread.CurrentThread.CurrentUICulture;
            Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo(book.Language);
            sb.AppendLine(PdfMessages.LegalNotice);
            Thread.CurrentThread.CurrentUICulture = backup;
        }

        private string SanitizeText(string text)
        {
            // Remove the custom tag ACR for acronyms
            var pattern = @"\[\[acr\s+def=(.*?)\]\](.*?)\[\[/acr\]\]";
            var regex = new Regex(pattern, RegexOptions.Singleline | RegexOptions.IgnoreCase);

            text = regex.Replace(text, match =>
            {
                string definition = match.Groups[1].Value.Trim();
                string term = match.Groups[2].Value.Trim();

                // Ignore replacement if term is null or longer than 60 characters (probably a false positive)
                if (string.IsNullOrEmpty(term) || term.Length > 60 || term.Contains("\r") || term.Contains("\n") ||
                    term.Contains("acr]") || term.Contains("[/acr") ||
                    definition.Contains("acr]") || definition.Contains("[/acr"))
                    return match.Value;

                if (!definition.Equals(term, StringComparison.CurrentCultureIgnoreCase))
                {
                    _dataContext.Acronyms.TryAdd(term, definition);
                    return $"{term} ({definition}) ";
                }
                else
                    return $"{term}";
            });

            return text;
        }
    }
}
