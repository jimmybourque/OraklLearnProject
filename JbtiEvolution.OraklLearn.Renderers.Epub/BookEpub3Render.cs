using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Rendering;
using JbtiEvolution.OraklLearn.Types.Storing;
using JbtiEvolution.OraklLearn.Types.Tracing;
using Markdig;
using System.Globalization;
using System.IO.Compression;
using System.Net;
using System.Security;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace JbtiEvolution.OraklLearn.Renderers.Epub;

/// <summary>
/// Produces a self-contained EPUB 3 publication from a <see cref="Book"/>.
/// Images and audio referenced by <see cref="StorageUri"/> are copied into the EPUB archive.
/// </summary>
public sealed class BookEpub3Render : IBookRenderable
{
    private const string LogoResourceName = "JbtiEvolution.OraklLearn.Renderers.Epub.Resources.orakllearn-logo-border.png";
    public const string EpubMimeType = "application/epub+zip";
    private const string XhtmlMimeType = "application/xhtml+xml";
    private const long MaximumMediaBytes = 64L * 1024 * 1024;

    private static readonly HttpClient MediaHttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(20)
    };

    private static readonly Regex MarkdownImageSource = new(
        "(?<prefix><img\\b[^>]*?\\bsrc\\s*=\\s*[\\\"'])(?<source>[^\\\"']+)(?<suffix>[\\\"'])",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex NonXmlNamedEntity = new(
        "&(?!(?:amp|lt|gt|quot|apos|#\\d+|#x[0-9a-fA-F]+);)[a-zA-Z][a-zA-Z0-9]+;",
        RegexOptions.CultureInvariant);

    private static readonly Regex AcronymTag = new(
        @"\[\[acr\s+def=(?<definition>[^\]\r\n]+)\]\](?<acronym>[^\r\n]*?)\[\[/acr\]\]",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private const string PageBreakMarker = "[[page-break]]";

    private readonly IStorage _catalogStorage;
    private readonly IStorage _workingStorage;
    private readonly MarkdownPipeline _markdownPipeline;
    private readonly Dictionary<string, string> _acronyms = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Creates an EPUB renderer able to retrieve public and in-progress media referenced by a book.
    /// </summary>
    public BookEpub3Render(IStorage catalogStorage, IStorage workingStorage)
    {
        _catalogStorage = catalogStorage ?? throw new ArgumentNullException(nameof(catalogStorage));
        _workingStorage = workingStorage ?? throw new ArgumentNullException(nameof(workingStorage));
        _markdownPipeline = new MarkdownPipelineBuilder()
            .UseAdvancedExtensions()
            .DisableHtml()
            .Build();
    }

    public string FileExtension { get; } = ObjectExtensions.ReleasedEpub;

    public string ContentType => EpubMimeType;

    public BookRenderOptions Options { get; set; } = new() { IncludeAudio = true };

    /// <summary>
    /// Renders the book as an EPUB 3 byte array. Missing optional media does not prevent the book from rendering.
    /// </summary>
    public byte[] RenderOutput(Guid jobId, Book book)
    {
        ArgumentNullException.ThrowIfNull(book);
        _acronyms.Clear();

        Epub3Labels.Culture = book.Language?.StartsWith("fr", StringComparison.OrdinalIgnoreCase) == true
            ? CultureInfo.GetCultureInfo("fr")
            : CultureInfo.GetCultureInfo("en");

        bool includeAudio = Options.IncludeAudio;
        var media = new EpubMediaRegistry(uri => ReadStorageAsset(uri, jobId), ReadRemoteAsset);
        IReadOnlyDictionary<string, StorageUri> markdownImageSources = BuildMarkdownImageSources(book);
        var documents = new List<EpubDocument>();
        var tocSections = new List<TableOfContentsSection>();

        EpubDocument titleDocument = CreateTitleDocument(book, media, markdownImageSources, includeAudio);
        EpubDocument legalNoticeDocument = CreateLegalNoticeDocument(book, media, markdownImageSources);
        documents.Add(titleDocument);
        documents.Add(legalNoticeDocument);

        int documentNumber = 1;
        for (int sectionIndex = 0; sectionIndex < book.Sections.Count; sectionIndex++)
        {
            Section section = book.Sections[sectionIndex];

            string sectionTitle = ValueOrFallback(section.Title, Epub3Labels.Section);

            var tocSection = new TableOfContentsSection(sectionTitle);

            for (int chapterIndex = 0; chapterIndex < section.Chapters.Count; chapterIndex++)
            {
                Chapter chapter = section.Chapters[chapterIndex];

                string chapterTitle = ValueOrFallback(chapter.Title, Epub3Labels.Chapter);

                if (sectionIndex > 0 && sectionIndex < book.Sections.Count - 1)
                    chapterTitle = $"{chapter.Index:00} - {chapterTitle}";

                string fileName = $"chapter-{documentNumber:D4}.xhtml";
                string id = $"chapter-{documentNumber:D4}";

                EpubDocument document = CreateChapterDocument(id, fileName, book.Language,
                    section, chapter, chapterIndex == 0, sectionTitle, chapterTitle, media,
                    markdownImageSources, includeAudio);

                documents.Add(document);
                tocSection.Documents.Add(document);
                documentNumber++;
            }

            if (tocSection.Documents.Count > 0 || section.Quiz?.Questions?.Count > 0)
            {
                if (section.Quiz?.Questions?.Count > 0)
                {
                    string quizPrefix = "quiz-" + (sectionIndex + 1).ToString("D2");
                    EpubDocument quizDocument = CreateQuizDocument(
                        quizPrefix + "-questions",
                        quizPrefix + "-questions.xhtml",
                        section,
                        book.Language);

                    EpubDocument answersDocument = CreateQuizAnswersDocument(
                        quizPrefix + "-answers",
                        quizPrefix + "-answers.xhtml",
                        section,
                        book.Language);

                    documents.Add(quizDocument);
                    documents.Add(answersDocument);
                    tocSection.Documents.Add(quizDocument);
                    tocSection.Documents.Add(answersDocument);
                }

                tocSections.Add(tocSection);
            }
        }

        EpubDocument? acronymsDocument = _acronyms.Count == 0
            ? null
            : CreateAcronymsDocument(book.Language);
        if (acronymsDocument != null)
            documents.Add(acronymsDocument);

        using var output = new MemoryStream();
        using (var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true, Encoding.UTF8))
        {
            // EPUB requires this first entry to be stored without compression.
            WriteTextEntry(archive, "mimetype", EpubMimeType, CompressionLevel.NoCompression);
            WriteTextEntry(archive, "META-INF/container.xml", CreateContainerXml(), CompressionLevel.Optimal);

            foreach (EpubDocument document in documents)
                WriteTextEntry(archive, $"OEBPS/text/{document.FileName}", document.Xhtml, CompressionLevel.Optimal);

            WriteTextEntry(archive, "OEBPS/nav.xhtml", CreateNavigationDocument(book, legalNoticeDocument, titleDocument, acronymsDocument, tocSections), CompressionLevel.Optimal);
            WriteTextEntry(archive, "OEBPS/styles/book.css", CreateStyleSheet(), CompressionLevel.Optimal);

            foreach (EpubAsset asset in media.Assets)
                WriteBinaryEntry(archive, $"OEBPS/{asset.Href}", asset.Content, CompressionLevel.Optimal);

            WriteXmlEntry(archive, "OEBPS/content.opf", CreatePackageDocument(jobId, book, documents, media.Assets));
        }

        return output.ToArray();
    }

    private EpubDocument CreateAcronymsDocument(string language)
    {
        string title = Epub3Labels.AcronymsTitle;
        var body = new StringBuilder();
        body.Append("<article class=\"acronyms\"><h1>").Append(Escape(title)).Append("</h1>");

        foreach (KeyValuePair<string, string> acronym in _acronyms.OrderBy(item => item.Key, StringComparer.OrdinalIgnoreCase))
        {
            body.Append("<p class=\"acronym-entry\"><strong>")
                .Append(Escape(acronym.Key))
                .Append(" -</strong> ")
                .Append(Escape(acronym.Value))
                .Append("</p>");
        }

        body.Append("</article>");
        return new EpubDocument("acronyms", "acronyms.xhtml", title,
            CreateXhtmlDocument(title, language, body.ToString()));
    }

    private static EpubDocument CreateQuizDocument(string id, string fileName, Section section, string language)
    {
        string quizTitle = $"{Epub3Labels.QuizTitle} {ToAlphabeticLabel(section.Index - 1)}";

        var body = new StringBuilder();
        body.Append("<article class=\"quiz\"><h1>").Append(Escape(quizTitle)).Append("</h1><ol>");

        foreach (QuizQuestion question in section.Quiz!.Questions)
        {
            body.Append("<li class=\"quiz-question\"><p>")
                .Append(Escape(question.Text))
                .Append("</p><ol type=\"a\">");

            foreach (QuizAnswer answer in question.Answers)
                body.Append("<li>").Append(Escape(answer.Text)).Append("</li>");

            body.Append("</ol></li>");
        }

        body.Append("</ol></article>");
        return new EpubDocument(id, fileName, quizTitle, CreateXhtmlDocument(quizTitle, language, body.ToString()));
    }

    private static string ToAlphabeticLabel(int index)
    {
        index = Math.Max(0, index);

        var label = new StringBuilder();
        do
        {
            label.Insert(0, (char)('A' + index % 26));
            index = index / 26 - 1;
        }
        while (index >= 0);

        return label.ToString();
    }

    private static EpubDocument CreateQuizAnswersDocument(string id, string fileName, Section section, string language)
    {
        string answersTitle = $"{Epub3Labels.QuizAnswersTitle} {ToAlphabeticLabel(section.Index - 1)}";

        var body = new StringBuilder();
        body.Append("<article class=\"quiz-answers\"><h1>").Append(Escape(answersTitle)).Append("</h1><ol>");

        foreach (QuizQuestion question in section.Quiz!.Questions)
        {
            body.Append("<li class=\"quiz-answer\"><p>")
                .Append(Escape(question.Text))
                .Append("</p><p><strong>")
                .Append(Escape(Epub3Labels.CorrectAnswer))
                .Append(":</strong> ");

            string[] correctAnswers = question.Answers
                .Where(answer => answer.IsRight)
                .Select(answer => answer.Text)
                .ToArray();
            body.Append(Escape(string.Join(", ", correctAnswers)));
            body.Append("</p></li>");
        }

        body.Append("</ol></article>");
        return new EpubDocument(id, fileName, answersTitle, CreateXhtmlDocument(answersTitle, language, body.ToString()));
    }

    private EpubDocument CreateLegalNoticeDocument(
        Book book,
        EpubMediaRegistry media,
        IReadOnlyDictionary<string, StorageUri> markdownImageSources)
    {
        var body = new StringBuilder();
        body.Append("<section class=\"legal-notice\">");

        byte[]? logoContent = ReadEmbeddedResource(LogoResourceName);
        EpubAsset? logo = logoContent == null
            ? null
            : media.AddEmbeddedAsset(LogoResourceName, logoContent, MediaKind.Image);
        AppendImage(body, logo, "JBTI Évolution", "legal-logo");
        body.Append(RenderMarkdown(Epub3Labels.LegalNotice, media, markdownImageSources));
        body.Append("</section>");

        return new EpubDocument(
            "legal-notice",
            "legal-notice.xhtml",
            Epub3Labels.LegalNoticeTitle,
            CreateXhtmlDocument(Epub3Labels.LegalNoticeTitle, book.Language, body.ToString()));
    }

    private EpubDocument CreateTitleDocument(Book book, EpubMediaRegistry media,
        IReadOnlyDictionary<string, StorageUri> markdownImageSources, bool includeAudio)
    {
        var body = new StringBuilder();

        body.Append("<section class=\"title-page\">");
        AppendImage(body, media.AddStorageAsset(book.ImageUri, MediaKind.Image, true), book.Title!, "cover-image");
        body.Append("<h1>").Append(Escape(book.Title!)).Append("</h1>");

        if (includeAudio)
            AppendAudio(body, media.AddStorageAsset(book.AudioSummaryUri, MediaKind.Audio));

        string? author = FormatAuthor(book.AuthorInfo);
        if (!string.IsNullOrWhiteSpace(author))
            body.Append("<p class=\"author\">").Append(Escape(author)).Append("</p>");

        if (book.Tags?.Length > 0)
        {
            string[] tags = book.Tags
                .Where(tag => !string.IsNullOrWhiteSpace(tag))
                .Select(tag => $"#{tag.Trim()}")
                .ToArray();

            if (tags.Length > 0)
            {
                body.Append("<ul class=\"tags\">");
                foreach (string tag in tags)
                    body.Append("<li>").Append(Escape(tag)).Append("</li>");
                body.Append("</ul>");
            }
        }

        if (!string.IsNullOrWhiteSpace(book.Summary))
        {
            body.Append("<section class=\"summary\"><h2>").Append(Escape(Epub3Labels.Summary)).Append("</h2>");
            body.Append(RenderMarkdown(book.Summary, media, markdownImageSources));
            body.Append("</section>");
        }

        body.Append("</section>");

        return new EpubDocument("title", "title.xhtml", book.Title!, CreateXhtmlDocument(book.Title!, book.Language, body.ToString()));
    }

    private EpubDocument CreateChapterDocument(string id, string fileName, string language,
        Section section, Chapter chapter, bool isFirstChapterInSection, string sectionTitle, string chapterTitle,
        EpubMediaRegistry media, IReadOnlyDictionary<string, StorageUri> markdownImageSources, bool includeAudio)
    {
        var body = new StringBuilder();
        body.Append("<article class=\"chapter\">");
        body.Append("<p class=\"section-heading\">").Append(Escape(sectionTitle)).Append("</p>");
        body.Append("<h1>").Append(Escape(chapterTitle)).Append("</h1>");

        AppendImage(body, media.AddStorageAsset(chapter.ImageUri, MediaKind.Image), chapterTitle, "chapter-image");

        if (includeAudio)
        {
            EpubAsset? chapterAudio = media.AddStorageAsset(chapter.AudioUri, MediaKind.Audio);
            if (chapterAudio != null)
                AppendAudio(body, chapterAudio);
        }

        if (!string.IsNullOrWhiteSpace(chapter.Content))
            body.Append(RenderMarkdown(chapter.Content, media, markdownImageSources));

        AppendReferences(body, chapter);
        body.Append("</article>");

        return new EpubDocument(id, fileName, chapterTitle, CreateXhtmlDocument(chapterTitle, language, body.ToString()));
    }

    private string RenderMarkdown(string markdown, EpubMediaRegistry media,
        IReadOnlyDictionary<string, StorageUri> markdownImageSources)
    {
        // EPUB output must contain the visible acronym and its definition, not the internal ACR markup.
        markdown = ExpandAcronymTags(markdown);
        string html = Markdown.ToHtml(markdown, _markdownPipeline);
        html = html.Replace($"<p>{PageBreakMarker}</p>", "<div class=\"page-break\"></div>", StringComparison.OrdinalIgnoreCase);
        html = InlineMarkdownImages(html, media, markdownImageSources);
        html = NonXmlNamedEntity.Replace(html, match => WebUtility.HtmlDecode(match.Value));

        try
        {
            // A valid XHTML fragment is mandatory in an EPUB content document.
            _ = XElement.Parse($"<div xmlns=\"http://www.w3.org/1999/xhtml\">{html}</div>", LoadOptions.PreserveWhitespace);
            return html;
        }
        catch (XmlException)
        {
            // Keep the source readable if an unsupported Markdown extension produces non-XHTML markup.
            return $"<pre>{Escape(markdown)}</pre>";
        }
    }

    private string ExpandAcronymTags(string text) =>
        AcronymTag.Replace(text, match =>
        {
            string definition = match.Groups["definition"].Value.Trim();
            string acronym = match.Groups["acronym"].Value.Trim();
            if (!string.IsNullOrWhiteSpace(definition) && !string.IsNullOrWhiteSpace(acronym))
                _acronyms.TryAdd(acronym, definition);

            return string.IsNullOrWhiteSpace(definition) || string.IsNullOrWhiteSpace(acronym)
                ? acronym
                : acronym;
        });

    private static string InlineMarkdownImages(string html, EpubMediaRegistry media,
        IReadOnlyDictionary<string, StorageUri> markdownImageSources)
    {
        return MarkdownImageSource.Replace(html, match =>
        {
            string source = WebUtility.HtmlDecode(match.Groups["source"].Value);
            EpubAsset? asset = null;

            if (markdownImageSources.TryGetValue(source, out StorageUri? storageUri))
                asset = media.AddStorageAsset(storageUri, MediaKind.Image);
            else if (source.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase))
                asset = media.AddDataImage(source);
            else if (Uri.TryCreate(source, UriKind.Absolute, out Uri? uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            {
                asset = media.AddRemoteImage(uri);
            }

            return asset == null
                ? match.Value
                : match.Groups["prefix"].Value + "../" + asset.Href + match.Groups["suffix"].Value;
        });
    }

    private static void AppendImage(StringBuilder body, EpubAsset? image, string altText, string cssClass)
    {
        if (image == null)
            return;

        body.Append("<figure class=\"").Append(cssClass).Append("\">");
        body.Append("<img src=\"../").Append(image.Href).Append("\" alt=\"").Append(Escape(altText)).Append("\" />");
        body.Append("</figure>");
    }

    private static void AppendAudio(StringBuilder body, EpubAsset? audio)
    {
        if (audio == null)
            return;

        body.Append("<section class=\"audio\">");
        body.Append("<audio controls=\"controls\" preload=\"metadata\">");
        body.Append("<source src=\"../").Append(audio.Href).Append("\" type=\"").Append(audio.MediaType).Append("\" />");
        body.Append("</audio></section>");
    }

    private static void AppendReferences(StringBuilder body, Chapter chapter)
    {
        ExternalSourceReference[] references = chapter.ExternalReferences?
            .Where(reference => reference != null)
            .ToArray() ?? [];

        if (references.Length == 0)
            return;

        body.Append("<section class=\"references\"><h2>").Append(Escape(Epub3Labels.References)).Append("</h2><ol>");
        foreach (ExternalSourceReference reference in references)
            body.Append("<li>").Append(Escape(reference.ToString())).Append("</li>");
        body.Append("</ol></section>");
    }

    private static byte[]? ReadEmbeddedResource(string resourceName)
    {
        using Stream? stream = typeof(BookEpub3Render).Assembly.GetManifestResourceStream(resourceName);
        if (stream == null)
            return null;

        using var content = new MemoryStream();
        stream.CopyTo(content);
        return content.ToArray();
    }

    private static string CreateNavigationDocument(Book book,
        EpubDocument legalNoticeDocument, EpubDocument titleDocument, EpubDocument? acronymsDocument,
        IReadOnlyList<TableOfContentsSection> sections)
    {
        var body = new StringBuilder();
        body.Append("<nav epub:type=\"toc\" id=\"toc\" role=\"doc-toc\"><h1>");
        body.Append(Escape(Epub3Labels.TableOfContent)).Append("</h1><ol>");
        body.Append("<li><a href=\"text/").Append(titleDocument.FileName).Append("\">");
        body.Append(Escape(titleDocument.Title)).Append("</a></li>");
        body.Append("<li><a href=\"text/").Append(legalNoticeDocument.FileName).Append("\">");
        body.Append(Escape(legalNoticeDocument.Title)).Append("</a></li>");
        foreach (TableOfContentsSection section in sections)
        {
            body.Append("<li><span>").Append(Escape(section.Title)).Append("</span><ol>");
            foreach (EpubDocument document in section.Documents)
            {
                body.Append("<li><a href=\"text/").Append(document.FileName).Append("\">");
                body.Append(Escape(document.Title)).Append("</a></li>");
            }
            body.Append("</ol></li>");
        }

        if (acronymsDocument != null)
        {
            body.Append("<li><a href=\"text/").Append(acronymsDocument.FileName).Append("\">");
            body.Append(Escape(acronymsDocument.Title)).Append("</a></li>");
        }

        body.Append("</ol></nav>");
        return CreateXhtmlDocument(Epub3Labels.TableOfContent, book.Language, body.ToString(), "styles/book.css");
    }

    private static XDocument CreatePackageDocument(Guid jobId, Book book,
        IReadOnlyList<EpubDocument> documents, IReadOnlyList<EpubAsset> assets)
    {
        XNamespace opf = "http://www.idpf.org/2007/opf";
        XNamespace dc = "http://purl.org/dc/elements/1.1/";
        Guid identifierSource = book.Bid == Guid.Empty ? jobId : book.Bid;
        string identifier = $"urn:uuid:{(identifierSource == Guid.Empty ? Guid.NewGuid() : identifierSource):D}";
        string language = string.IsNullOrWhiteSpace(book.Language) ? "en" : book.Language;

        var metadata = new XElement(opf + "metadata",
            new XAttribute(XNamespace.Xmlns + "dc", dc),
            new XElement(dc + "identifier", new XAttribute("id", "book-id"), identifier),
            new XElement(dc + "title", book.Title!),
            new XElement(dc + "language", language),
            new XElement(opf + "meta", new XAttribute("property", "dcterms:modified"),
                DateTimeOffset.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")));

        string? author = FormatAuthor(book.AuthorInfo);
        if (!string.IsNullOrWhiteSpace(author))
            metadata.Add(new XElement(dc + "creator", author));

        if (book.Created != default)
            metadata.Add(new XElement(dc + "date", book.Created.ToUniversalTime().ToString("yyyy-MM-dd")));

        var manifest = new XElement(opf + "manifest",
            new XElement(opf + "item",
                new XAttribute("id", "nav"),
                new XAttribute("href", "nav.xhtml"),
                new XAttribute("media-type", XhtmlMimeType),
                new XAttribute("properties", "nav")),
            new XElement(opf + "item",
                new XAttribute("id", "stylesheet"),
                new XAttribute("href", "styles/book.css"),
                new XAttribute("media-type", "text/css")));

        foreach (EpubDocument document in documents)
        {
            manifest.Add(new XElement(opf + "item",
                new XAttribute("id", document.Id),
                new XAttribute("href", $"text/{document.FileName}"),
                new XAttribute("media-type", XhtmlMimeType)));
        }

        foreach (EpubAsset asset in assets)
        {
            var item = new XElement(opf + "item",
                new XAttribute("id", asset.Id),
                new XAttribute("href", asset.Href),
                new XAttribute("media-type", asset.MediaType));

            if (asset.IsCover)
                item.SetAttributeValue("properties", "cover-image");

            manifest.Add(item);
        }

        var spine = new XElement(opf + "spine");
        foreach (EpubDocument document in documents)
            spine.Add(new XElement(opf + "itemref", new XAttribute("idref", document.Id)));

        return new XDocument(
            new XDeclaration("1.0", "utf-8", null),
            new XElement(opf + "package",
                new XAttribute("version", "3.0"),
                new XAttribute("unique-identifier", "book-id"),
                metadata,
                manifest,
                spine));
    }

    private static string CreateContainerXml() => """
        <?xml version="1.0" encoding="UTF-8"?>
        <container version="1.0" xmlns="urn:oasis:names:tc:opendocument:xmlns:container">
          <rootfiles>
            <rootfile full-path="OEBPS/content.opf" media-type="application/oebps-package+xml" />
          </rootfiles>
        </container>
        """;

    private static string CreateXhtmlDocument(string title, string language, string body, string styleSheetHref = "../styles/book.css") => $$"""
        <?xml version="1.0" encoding="UTF-8"?>
        <!DOCTYPE html>
        <html xmlns="http://www.w3.org/1999/xhtml" xmlns:epub="http://www.idpf.org/2007/ops" xml:lang="{{Escape(language)}}" lang="{{Escape(language)}}">
        <head>
          <title>{{Escape(title)}}</title>
          <meta charset="utf-8" />
          <link rel="stylesheet" type="text/css" href="{{styleSheetHref}}" />
        </head>
        <body>
        {{body}}
        </body>
        </html>
        """;

    private static string CreateStyleSheet() => """
        body { font-family: serif; line-height: 1.55; margin: 5%; color: #1f2937; }
        h1, h2 { line-height: 1.2; page-break-after: avoid; }
        h1 { font-size: 1.7em; }
        h2 { font-size: 1.25em; margin-top: 1.8em; }
        p {
          orphans: 2;
          widows: 2;
          text-align: justify;
          text-justify: inter-word;
          -epub-hyphens: auto;
          -webkit-hyphens: auto;
          hyphens: auto;
        }
        ol, ul, li { text-align: left; }
        li { orphans: 2; widows: 2; }
        img { height: auto; max-width: 100%; }
        figure { margin: 1.5em auto; text-align: center; }
        .cover-image img { max-height: 75vh; }
        .legal-logo img { width:40%; max-width: 40%; height: auto; }
        .legal-notice { text-align: left; }
        .legal-notice h1:last-of-type + p,
        .legal-notice h1:last-of-type + p ~ p { margin: 0; line-height: 1.2; }
        .page-break { break-before: page; page-break-before: always; height: 0; }
        .quiz-question > p, .quiz-answer > p { text-align: left; }
        .title-page { text-align: center; }
        .title-page .summary, .title-page .audio { text-align: left; }
        .author { font-size: 1.15em; font-style: italic; }
        .tags { color: #4b5563; margin: 1em 0; padding-left: 1.5em; text-align: left; }
        .tags li { margin: 0.2em 0; }
        .section-heading { color: #475569; font-size: 0.95em; font-variant: small-caps; margin-bottom: 0.25em; }
        .audio { margin: 1.5em 0; }
        audio { max-width: 100%; width: 100%; }
        .related-content, .references { border-top: 1px solid #cbd5e1; margin-top: 2em; padding-top: 0.5em; }
        pre { overflow-wrap: normal; overflow-x: auto; white-space: pre-wrap; }
        code { font-family: monospace; }
        table { border-collapse: collapse; display: block; max-width: 100%; overflow-x: auto; }
        th, td { border: 1px solid #94a3b8; padding: 0.35em 0.5em; vertical-align: top; }
        blockquote { border-left: 0.25em solid #94a3b8; margin-left: 0; padding-left: 1em; }
        """;

    private static IReadOnlyDictionary<string, StorageUri> BuildMarkdownImageSources(Book book)
    {
        var sources = new Dictionary<string, StorageUri>(StringComparer.Ordinal);

        void Add(StorageUri? image)
        {
            if (!string.IsNullOrWhiteSpace(image?.Uri))
                sources.TryAdd(image.Uri, image);
        }

        Add(book.ImageUri);
        foreach (Section section in book.Sections ?? [])
            foreach (Chapter chapter in section.Chapters ?? [])
                Add(chapter.ImageUri);

        return sources;
    }

    private byte[]? ReadStorageAsset(StorageUri uri, Guid jobId)
    {
        if (string.IsNullOrWhiteSpace(uri.Uri))
            return null;

        if (Uri.TryCreate(uri.Uri, UriKind.Absolute, out Uri? remoteUri)
            && (remoteUri.Scheme == Uri.UriSchemeHttp || remoteUri.Scheme == Uri.UriSchemeHttps))
        {
            return ReadRemoteAsset(remoteUri);
        }

        try
        {
            IStorage storage = uri.Scopes == StorageScopes.Working ? _workingStorage : _catalogStorage;
            var tracer = new LogTracer();
            Stream? source = storage.ReadStream(tracer, uri.Uri, jobId.ToString("N"));

            if (source == null || tracer.HasError)
                return null;

            using (source)
                return ReadBoundedStream(source);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static byte[]? ReadRemoteAsset(Uri uri)
    {
        try
        {
            using HttpResponseMessage response = MediaHttpClient
                .GetAsync(uri, HttpCompletionOption.ResponseHeadersRead)
                .GetAwaiter()
                .GetResult();

            if (!response.IsSuccessStatusCode
                || response.Content.Headers.ContentLength > MaximumMediaBytes)
            {
                return null;
            }

            using Stream stream = response.Content.ReadAsStream();
            return ReadBoundedStream(stream);
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (TaskCanceledException)
        {
            return null;
        }
        catch (IOException)
        {
            return null;
        }
    }

    private static byte[]? ReadBoundedStream(Stream source)
    {
        using var destination = new MemoryStream();
        byte[] buffer = new byte[81920];

        int read;
        while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
        {
            if (destination.Length + read > MaximumMediaBytes)
                return null;

            destination.Write(buffer, 0, read);
        }

        return destination.ToArray();
    }

    private static void WriteTextEntry(ZipArchive archive, string path, string content, CompressionLevel compressionLevel)
    {
        ZipArchiveEntry entry = archive.CreateEntry(path, compressionLevel);
        using Stream stream = entry.Open();
        using var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: false);
        writer.Write(content);
    }

    private static void WriteBinaryEntry(ZipArchive archive, string path, byte[] content, CompressionLevel compressionLevel)
    {
        ZipArchiveEntry entry = archive.CreateEntry(path, compressionLevel);
        using Stream stream = entry.Open();
        stream.Write(content, 0, content.Length);
    }

    private static void WriteXmlEntry(ZipArchive archive, string path, XDocument document)
    {
        ZipArchiveEntry entry = archive.CreateEntry(path, CompressionLevel.Optimal);
        using Stream stream = entry.Open();
        using var writer = XmlWriter.Create(stream, new XmlWriterSettings
        {
            Encoding = new UTF8Encoding(false),
            Indent = true
        });
        document.Save(writer);
    }

    private static string? FormatAuthor(AuthorInfo? author)
    {
        if (author == null || string.IsNullOrWhiteSpace(author.Firstname))
            return null;

        return author.Lastname > 0
            ? $"{author.Firstname} {author.Lastname}"
            : author.Firstname;
    }

    private static string ValueOrFallback(string? value, string fallback) =>
        string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();

    private static string Escape(string? value) => SecurityElement.Escape(value ?? string.Empty) ?? string.Empty;

    private sealed class EpubMediaRegistry(Func<StorageUri, byte[]?> storageAssetReader,
        Func<Uri, byte[]?> remoteAssetReader)
    {
        private readonly Dictionary<string, EpubAsset> _assetsBySource = new(StringComparer.Ordinal);
        private readonly List<EpubAsset> _assets = [];
        private int _imageNumber;
        private int _audioNumber;

        public IReadOnlyList<EpubAsset> Assets => _assets;

        public EpubAsset? AddStorageAsset(StorageUri? source, MediaKind expectedKind, bool isCover = false)
        {
            if (string.IsNullOrWhiteSpace(source?.Uri))
                return null;

            string key = $"storage:{source.Scopes}:{source.Uri}:{expectedKind}";
            if (_assetsBySource.TryGetValue(key, out EpubAsset? existing))
            {
                existing.IsCover |= isCover;
                return existing;
            }

            byte[]? content = storageAssetReader(source);
            return content == null ? null : AddAsset(key, source.Uri, content, expectedKind, isCover);
        }

        public EpubAsset? AddEmbeddedAsset(string resourceName, byte[] content, MediaKind expectedKind)
        {
            string key = $"embedded:{resourceName}:{expectedKind}";
            if (_assetsBySource.TryGetValue(key, out EpubAsset? existing))
                return existing;

            return AddAsset(key, resourceName, content, expectedKind, false);
        }

        public EpubAsset? AddRemoteImage(Uri source)
        {
            string key = $"remote:{source.AbsoluteUri}";
            if (_assetsBySource.TryGetValue(key, out EpubAsset? existing))
                return existing;

            byte[]? content = remoteAssetReader(source);
            return content == null ? null : AddAsset(key, source.AbsolutePath, content, MediaKind.Image, false);
        }

        public EpubAsset? AddDataImage(string source)
        {
            int separator = source.IndexOf(',');
            if (separator < 0 || !source[..separator].Contains(";base64", StringComparison.OrdinalIgnoreCase))
                return null;

            try
            {
                byte[] content = Convert.FromBase64String(source[(separator + 1)..]);
                string key = "data:" + Convert.ToHexString(SHA256.HashData(content));
                if (_assetsBySource.TryGetValue(key, out EpubAsset? existing))
                    return existing;

                return AddAsset(key, source[..separator], content, MediaKind.Image, false);
            }
            catch (FormatException)
            {
                return null;
            }
        }

        private EpubAsset? AddAsset(string key, string sourceName, byte[] content, MediaKind expectedKind, bool isCover)
        {
            if (!TryGetMediaType(content, sourceName, expectedKind, out string? mediaType, out string? extension))
                return null;

            int number = expectedKind == MediaKind.Image ? ++_imageNumber : ++_audioNumber;
            string folder = expectedKind == MediaKind.Image ? "images" : "audio";
            string prefix = expectedKind == MediaKind.Image ? "image" : "audio";
            var asset = new EpubAsset($"{prefix}-{number:D4}", $"{folder}/{prefix}-{number:D4}{extension}", mediaType, content)
            {
                IsCover = isCover
            };

            _assetsBySource.Add(key, asset);
            _assets.Add(asset);
            return asset;
        }

        private static bool TryGetMediaType(byte[] content, string sourceName, MediaKind expectedKind,
            out string mediaType, out string extension)
        {
            string sourceExtension = Path.GetExtension(sourceName.Split('?', '#')[0]).ToLowerInvariant();
            mediaType = string.Empty;
            extension = string.Empty;

            if (expectedKind == MediaKind.Image)
            {
                if (StartsWith(content, 0x89, 0x50, 0x4E, 0x47))
                    (mediaType, extension) = ("image/png", ".png");
                else if (StartsWith(content, 0xFF, 0xD8, 0xFF))
                    (mediaType, extension) = ("image/jpeg", ".jpg");
                else if (StartsWith(content, 0x47, 0x49, 0x46, 0x38))
                    (mediaType, extension) = ("image/gif", ".gif");
                else if (StartsWith(content, 0x52, 0x49, 0x46, 0x46) && content.Length > 11
                    && Encoding.ASCII.GetString(content, 8, 4) == "WEBP")
                    (mediaType, extension) = ("image/webp", ".webp");
                else if (sourceExtension == ".svg")
                    (mediaType, extension) = ("image/svg+xml", ".svg");
                else
                    return false;
            }
            else
            {
                if (StartsWith(content, 0x49, 0x44, 0x33)
                    || (content.Length > 1 && content[0] == 0xFF && (content[1] & 0xE0) == 0xE0)
                    || sourceExtension == ".mp3")
                    (mediaType, extension) = ("audio/mpeg", ".mp3");
                else if (StartsWith(content, 0x4F, 0x67, 0x67, 0x53) || sourceExtension is ".ogg" or ".opus")
                    (mediaType, extension) = ("audio/ogg", sourceExtension == ".opus" ? ".opus" : ".ogg");
                else if (StartsWith(content, 0x52, 0x49, 0x46, 0x46) && content.Length > 11
                    && Encoding.ASCII.GetString(content, 8, 4) == "WAVE")
                    (mediaType, extension) = ("audio/wav", ".wav");
                else if (sourceExtension is ".m4a" or ".mp4")
                    (mediaType, extension) = ("audio/mp4", sourceExtension);
                else
                    return false;
            }

            return true;
        }

        private static bool StartsWith(byte[] value, params byte[] prefix) =>
            value.Length >= prefix.Length && prefix.Select((item, index) => value[index] == item).All(matches => matches);
    }

    private sealed class EpubAsset(string id, string href, string mediaType, byte[] content)
    {
        public string Id { get; } = id;
        public string Href { get; } = href;
        public string MediaType { get; } = mediaType;
        public byte[] Content { get; } = content;
        public bool IsCover { get; set; }
    }

    private sealed class EpubDocument(string id, string fileName, string title, string xhtml)
    {
        public string Id { get; } = id;
        public string FileName { get; } = fileName;
        public string Title { get; } = title;
        public string Xhtml { get; } = xhtml;
    }

    private sealed class TableOfContentsSection(string title)
    {
        public string Title { get; } = title;
        public List<EpubDocument> Documents { get; } = [];
    }

    private enum MediaKind
    {
        Image,
        Audio
    }
}
