using JbtiEvolution.OraklLearn.Inference;
using JbtiEvolution.OraklLearn.OpenAI.Models;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using System.Reflection;
using System.Text;

namespace JbtiEvolution.OraklLearn.Generator.Books
{
    public class AiTextWriter
    {
        private readonly ITracable _tracer;
        private readonly IInferenceScopes _inference;
        private readonly string _language;
        private readonly SystemSettings _systemSettings;
        private readonly int _minimumChapterCount;
        private readonly decimal _minimumSuccessRate;
        private readonly int _maximumExternalReferences;
        private readonly CancellationToken _cancellationToken;

        public string Title { get; private set; }
        public string Content { get; private set; }
        public string[] Keywords { get; private set; }
        public ExternalSourceReference[] ExternalReferences { get; private set; }


        public AiTextWriter(SystemSettings systemSettings, ITracable tracer, IInferenceScopes inference,
            string language, int minimumChapterCount, decimal minimumSuccessRate, int maximumExternalReferences,
            CancellationToken cancellationToken)
        {
            _systemSettings = systemSettings ?? throw new ArgumentNullException(nameof(systemSettings));
            _tracer = tracer ?? throw new ArgumentNullException(nameof(tracer));
            _inference = inference ?? throw new ArgumentNullException(nameof(inference));
            _language = language ?? throw new ArgumentNullException(nameof(language));
            _cancellationToken = cancellationToken;

            const int MINIMUM_CHAPTER_COUNT = 2;
            _minimumChapterCount = minimumChapterCount < MINIMUM_CHAPTER_COUNT ?
                throw new ArgumentOutOfRangeException(nameof(minimumChapterCount), $"Minimum chapter count must be at least {MINIMUM_CHAPTER_COUNT}.")
                : minimumChapterCount;

            const decimal MINIMUM_SUCCESS_RATE = 0.30M;
            _minimumSuccessRate = minimumSuccessRate < MINIMUM_SUCCESS_RATE ?
                throw new ArgumentOutOfRangeException(nameof(minimumSuccessRate), $"Minimum success rate must be at least {MINIMUM_SUCCESS_RATE}.")
                : minimumSuccessRate;

            const decimal MINIMUM_EXT_REF = 2;
            const decimal MAXIMUM_EXT_REF = 15;
            _maximumExternalReferences = maximumExternalReferences < MINIMUM_EXT_REF || maximumExternalReferences > MAXIMUM_EXT_REF ?
                throw new ArgumentOutOfRangeException(nameof(maximumExternalReferences), $"Maximum number of external references must be between {MINIMUM_EXT_REF} and {MAXIMUM_EXT_REF}.")
                : maximumExternalReferences;
        }


        /// <summary>
        /// Checks whether the AI text writer is able to process the book according to the given
        /// settings and content. Produces the required content as specified by those settings.
        /// </summary>
        public bool CanProcess(ContentWriterSettings settings, Book book)
        {
            _ = settings ?? throw new ArgumentNullException(nameof(settings));

            _tracer.TraceEvent(Severity.Information, SystemCodes.AiTextWriterProcessing,
               string.Format(SystemCodesMessages.AiTextWriterProcessing, settings.Scope));

            _tracer.TraceEvent(Severity.Information, SystemCodes.AiTextWriterProcessing,
              settings.ToString());

            switch (settings.Scope)
            {
                case ContentWriterScope.Summary: return CanProcessSummary(settings, book);
                case ContentWriterScope.Introduction: return CanProcessIntroduction(settings, book);
                case ContentWriterScope.Chapter: return CanProcessChapter(settings, book);
                case ContentWriterScope.Conclusion: return CanProcessConclusion(settings, book);
                default:
                    _tracer.TraceEvent(Severity.Error, SystemCodes.UnsupportedContentScope,
                        string.Format(SystemCodesMessages.UnsupportedContentScope, settings.Scope));
                    return false;
            }
        }


        private bool CanProcessSummary(ContentWriterSettings settings, Book book)
        {
            if (!settings.WriteTitle && !settings.WriteTags && !settings.WriteContent)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.AiTextWritterMissingOption1, SystemCodesMessages.AiTextWritterMissingOption);
                return false;
            }


            if (!CanCombineChapterSummaries(settings, book, out string? summary))
                return false;

            List<Task<bool>> tasks = [];

            if (settings.WriteTitle)
                tasks.Add(Task.Run(() =>
                {
                    if (!CanWriteTitle(settings.Scope, summary!, out string? title))
                        return false;

                    Title = title!.Trim('\'', '"').Trim();
                    return true;
                }));

            if (settings.WriteTags)
                tasks.Add(Task.Run(() =>
                {
                    if (!CanWriteKeywords(summary!, out string[]? keywords))
                        return false;

                    Keywords = keywords!;
                    return true;
                }));

            if (settings.WriteContent)
                tasks.Add(Task.Run(() =>
                {
                    if (!CanWriteOverview(ContentWriterScope.Summary, summary!, out string? content))
                        return false;

                    Content = content!;
                    return true;
                }));


            Task.WaitAll([.. tasks]);
            return tasks.All(t => t.Result);
        }


        private bool CanProcessIntroduction(ContentWriterSettings settings, Book book)
        {
            if (!settings.WriteContent)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.AiTextWritterMissingOption2, SystemCodesMessages.AiTextWritterMissingOption);
                return false;
            }

            if (!CanCombineChapterSummaries(settings, book, out string? summary) ||
                !CanWriteOverview(ContentWriterScope.Introduction, summary!, out string? content))
                return false;

            Content = content!;
            return true;
        }


        private bool CanProcessChapter(ContentWriterSettings settings, Book book)
        {
            if (!settings.WriteTitle && !settings.WriteContent && !settings.WriteExternalReferences)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.AiTextWritterMissingOption3,
                    SystemCodesMessages.AiTextWritterMissingOption);
                return false;
            }

            if (!settings.SectionIndex.HasValue || !settings.ChapterIndex.HasValue)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.AiTextWritterMissingChapterIndex,
                    SystemCodesMessages.AiTextWritterMissingChapterIndex);
                return false;
            }

            if (!CanCombineChapterSummaries(settings, book, out string? summary) ||
                !CanGetChapter(settings, book, out Section? section, out Chapter? chapter))
                return false;


            List<Task<bool>> tasks = [];

            if (settings.WriteContent)
                tasks.Add(Task.Run(() =>
                {
                    if (!CanWriteChapterContent(book, section!, chapter!, summary!, out string? content))
                        return false;

                    Content = content!;
                    return true;
                }));

            if (settings.WriteTitle)
                tasks.Add(Task.Run(() =>
                {
                    var text = !string.IsNullOrWhiteSpace(Content) ? Content!
                        : book.Sections[settings.SectionIndex.Value].Chapters[settings.ChapterIndex.Value].Content!;

                    if (!CanWriteTitle(ContentWriterScope.Chapter, text, out string? title))
                        return false;

                    Title = title!.Trim('\'', '"').Trim();
                    return true;
                }));

            if (settings.WriteExternalReferences)
                tasks.Add(Task.Run(() =>
                {
                    Chapter chapter = new()
                    {
                        Content = !string.IsNullOrWhiteSpace(Content) ? Content!
                            : book.Sections[settings.SectionIndex.Value].Chapters[settings.ChapterIndex.Value].Content
                    };

                    TextAIGenerator generator = new(_systemSettings, new BookSettings(), _tracer, _inference, _cancellationToken);
                    if (!generator.CanListExternalBookSources(Guid.Empty, book, section!, chapter, _maximumExternalReferences))
                        return false;

                    ExternalReferences = chapter.ExternalReferences!;
                    return true;
                }));


            Task.WaitAll([.. tasks]);
            return tasks.All(t => t.Result);
        }


        private bool CanProcessConclusion(ContentWriterSettings settings, Book book)
        {
            if (!settings.WriteContent)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.AiTextWritterMissingOption4, SystemCodesMessages.AiTextWritterMissingOption);
                return false;
            }

            if (!CanCombineChapterSummaries(settings, book, out string? summary) ||
                !CanWriteOverview(ContentWriterScope.Conclusion, summary!, out string? content))
                return false;

            Content = content!;
            return true;
        }


        private bool CanWriteKeywords(string text, out string[]? keywords)
        {
            keywords = null;
            _tracer.TraceEvent(Severity.Information, SystemCodes.IdentifyingKeywords, SystemCodesMessages.IdentifyingKeywords);

            var prompts = PromptBuilder.WriteKeywordsFromText(text, _language);

            RequestChat request = new(_inference.LongContentChat.Model, prompts)
            {
                Temperature = 0.3F,
                MaxTokens = _systemSettings.DefaultMaxTokens
            };

            (var result, var _) = _inference.DefaultChat
                .CompleteChat(request, MethodBase.GetCurrentMethod()!.Name, _cancellationToken).GetAwaiter().GetResult();

            string[]? lines = result?.Trim().Split("\n", StringSplitOptions.RemoveEmptyEntries);

            if (lines == null || lines.Length == 0)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.WriteKeywordsNoAiResponse, SystemCodesMessages.WriteKeywordsNoAiResponse);
                return false;
            }

            lines = lines.Select(l => l.Trim('\'', '"').Trim()).ToArray();
            keywords = lines;
            return true;
        }


        private bool CanWriteTitle(ContentWriterScope scope, string text, out string? title)
        {
            title = null;
            _tracer.TraceEvent(Severity.Information, SystemCodes.IdentifyingTextTitle, SystemCodesMessages.IdentifyingTextTitle);

            var prompts = PromptBuilder.WriteTitleFromText(scope, text, _language);

            RequestChat request = new(_inference.LongContentChat.Model, prompts)
            {
                Temperature = 0.3F,
                MaxTokens = _systemSettings.DefaultMaxTokens
            };

            (var result, var _) = _inference.DefaultChat
                .CompleteChat(request, MethodBase.GetCurrentMethod()!.Name, _cancellationToken).GetAwaiter().GetResult();

            if (string.IsNullOrWhiteSpace(result))
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.WriteTitleNoAiResponse, SystemCodesMessages.WriteTitleNoAiResponse);
                return false;
            }

            title = result;
            return true;
        }


        /// <summary>
        /// Checks if the book has the required number of chapters to proceed with AI text writing.
        /// </summary>
        private bool HasRequiredChapters(Book book, int minimum)
        {
            int chapterCount = 0;

            for (int s = 1; s < book.Sections.Count - 1; s++)
            {
                if (book.Sections[s].Chapters != null && book.Sections[s].Chapters.Count > 0)
                    foreach (var chapter in book.Sections[s].Chapters)
                        chapterCount++;
            }

            if (chapterCount < minimum)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.AiTextWriterNotEnoughChapters,
                    string.Format(SystemCodesMessages.AiTextWriterNotEnoughChapters, chapterCount, minimum));
                return false;
            }

            return true;
        }


        /// <summary>
        /// Generate content corresponding to the specific scope of a book based on the summaries of its chapters.
        /// </summary>
        private bool CanWriteOverview(ContentWriterScope scope, string summary, out string? content)
        {
            content = null;

            _tracer.TraceEvent(Severity.Information, SystemCodes.WriteOverview,
                string.Format(SystemCodesMessages.WriteOverview, scope));

            var prompts = PromptBuilder.SynthesisBook(scope, summary, _language);

            RequestChat request = new(_inference.LongContentChat.Model, prompts)
            {
                Temperature = 0.3F,
                MaxTokens = _systemSettings.DefaultMaxTokens
            };

            (var text, var _) = _inference.DefaultChat
                .CompleteChat(request, MethodBase.GetCurrentMethod()!.Name, _cancellationToken).GetAwaiter().GetResult();

            if (string.IsNullOrWhiteSpace(text))
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.SynthesisBookNoAiResponse, SystemCodesMessages.SynthesisBookNoAiResponse);
                return false;
            }

            content = text;
            return true;
        }


        /// <summary>
        /// Generate the content for the chapter by using its title and drawing on information 
        /// provided in the other chapters.
        /// </summary>
        private bool CanWriteChapterContent(Book book, Section section, Chapter chapter, string summary,
            out string? content)
        {
            content = null;

            _tracer.TraceEvent(Severity.Information, SystemCodes.WriteChapterContent,
                SystemCodesMessages.WriteChapterContent);

            var prompts = PromptBuilder.WriteChapterContent(book, section, chapter, summary, _language);

            RequestChat request = new(_inference.LongContentChat.Model, prompts)
            {
                Temperature = 0.5F,
                TopP = 0.3F,
                MaxTokens = _systemSettings.DefaultMaxTokens
            };

            (var text, var _) = _inference.DefaultChat
                .CompleteChat(request, MethodBase.GetCurrentMethod()!.Name, _cancellationToken).GetAwaiter().GetResult();

            if (string.IsNullOrWhiteSpace(text))
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.WriteChapterContentNoAiResponse,
                    SystemCodesMessages.WriteChapterContentNoAiResponse);
                return false;
            }

            content = text;
            return true;
        }


        /// <summary>
        /// Iterate over each chapter, summarize them, and compile the results into one comprehensive text.
        /// </summary>
        private bool CanCombineChapterSummaries(ContentWriterSettings settings, Book book, out string? bookSummary)
        {
            bookSummary = null;
            List<Task<string?>> tasks = [];

            if (!HasRequiredChapters(book, _minimumChapterCount))
                return false;

            // Generate a report of highlights or key points of each chapters
            if (book.Sections.Count <= 2 /* excluding introduction and conclusion */ )
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.CombineChapterNoChapterFound, SystemCodesMessages.CombineChapterNoChapterFound);
                return false;
            }

            if (book.Sections.Any(section => section.Chapters == null || section.Chapters.Count == 0))
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.SummarizingChaptersMissingChapter,
                    SystemCodesMessages.SummarizingChaptersMissingChapter);
                return false;
            }


            for (int s = 1; s < book.Sections.Count - 1; s++)
            {
                for (int c = 0; c < book.Sections[s].Chapters.Count; c++)
                {
                    if (settings.Scope == ContentWriterScope.Chapter && s == settings.SectionIndex && c == settings.ChapterIndex)
                    {
                        // Skip the active chapter: used when generating content for a specific chapter.
                        continue;
                    }

                    Section section = book.Sections[s];
                    Chapter chapter = book.Sections[s].Chapters[c];

                    if ((settings.Scope == ContentWriterScope.Chapter))
                    {
                        // Generate content for a specific chapter, utilizing data from other chapters as needed.
                        // Ensure the content does not duplicate information already covered elsewhere.

                        // Combine section and chapter titles with the chapter content, if available.
                        if (!CanCombineChapterData(section, chapter, true, out string? mergedText))
                            return false;

                        if (!string.IsNullOrWhiteSpace(chapter.Content))
                            // If content is available, synthesize the chapter with the merged text
                            // -> section and chapter titles + content
                            tasks.Add(Task.Run(() => SynthesisChapter(section, chapter, mergedText!)));
                        else
                            // If no content is available, just return the merged text
                            // -> section and chapter titles
                            tasks.Add(Task.Run(() => mergedText));
                    }
                    else // Summary, Introduction, or Conclusion
                    {
                        // Create a text summarizing all chapter content, while excluding the book's summary,
                        // introduction, and conclusion.

                        if (!CanCombineChapterData(section, chapter, false, out string? mergedText))
                            return false;

                        tasks.Add(Task.Run(() => SynthesisChapter(section, chapter, mergedText!)));
                    }
                }
            }

            Task.WaitAll([.. tasks]);

            if (tasks.Any(t => t.Result == null))
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.SummarizingIndividualChapterFailed,
                    SystemCodesMessages.SummarizingIndividualChapterFailed);
                return false;
            }

            if (!HasEnoughSuccess(tasks))
                return false;


            // Combine all individual summaries into one comprehensive text.
            StringBuilder summary = new();

            tasks.ForEach(task =>
            {
                if (task.Result != "")
                {
                    summary.AppendLine();
                    summary.AppendLine(task.Result);
                }
            });

            bookSummary = summary.ToString();
            return true;
        }


        /// <summary>
        /// Summarization must cover at least 80% of the chapters, allowing for a maximum of four 
        /// unsuccessful attempts (ignored). This ensures enough information is gathered to produce
        /// the book’s summary, introduction, and conclusion.
        /// </summary>
        private bool HasEnoughSuccess(List<Task<string?>> tasks)
        {
            int ignoredCount = tasks.Count(t => t.Result == "");
            int successRate = (tasks.Count - ignoredCount) * 100 / tasks.Count;

            _tracer.TraceEvent(Severity.Information, SystemCodes.SummarizingBookSuccessRate,
                string.Format(SystemCodesMessages.SummarizingBookSuccessRate, successRate, ignoredCount));

            if (successRate < _minimumSuccessRate || ignoredCount > _minimumChapterCount)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.SummarizingBookUnsuccessful,
                    string.Format(SystemCodesMessages.SummarizingBookUnsuccessful, successRate, ignoredCount));
                return false;
            }

            return true;
        }


        /// <summary>
        /// Synthesizes by using AI a chapter from a section by combining its title, content, and other relevant data.
        /// </summary>
        private async Task<string?> SynthesisChapter(Section section, Chapter chapter, string mergedText)
        {
            _tracer.TraceEvent(Severity.Information, SystemCodes.SynthesisChapter,
                string.Format(SystemCodesMessages.SynthesisChapter, section.Index, chapter.Index, chapter.Title));

            var prompts = PromptBuilder.SynthesisChapter(mergedText!, _language);

            RequestChat request = new(_inference.LongContentChat.Model, prompts)
            {
                Temperature = 0.3F,
                MaxTokens = _systemSettings.DefaultMaxTokens
            };

            (var summary, var _) = await _inference.DefaultChat
                .CompleteChat(request, MethodBase.GetCurrentMethod()!.Name, _cancellationToken);

            if (string.IsNullOrWhiteSpace(summary))
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.SynthesisChapterNoAiResponse,
                    string.Format(SystemCodesMessages.SynthesisChapterNoAiResponse, section.Index, chapter.Index));
                return null;
            }

            return summary;
        }


        /// <summary>
        /// Combines the section and chapter data into a single text.
        /// </summary>
        private bool CanCombineChapterData(Section section, Chapter chapter, bool optionalContent, out string? text)
        {
            text = null;

            bool hasSectionTitle = !string.IsNullOrWhiteSpace(section.Title);
            bool hasChapterTitle = !string.IsNullOrWhiteSpace(chapter.Title);
            bool hasChapterContent = !string.IsNullOrWhiteSpace(chapter.Content) || optionalContent;

            if (!hasSectionTitle || !hasChapterTitle || !hasChapterContent)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.SynthesisChapterFailed,
                    string.Format(SystemCodesMessages.SynthesisChapterFailed,
                        section.Index, chapter.Index, hasSectionTitle, hasChapterTitle, hasChapterContent));
                return false;
            }

            StringBuilder sb = new();

            if (hasSectionTitle)
                sb.AppendLine($"{SystemCodesMessages.Section}: {section.Index}: {section.Title}");

            if (hasChapterTitle)
                sb.AppendLine($"{SystemCodesMessages.Chapter}: {chapter.Index}: {chapter.Title}");

            if (hasChapterContent)
                sb.AppendLine(chapter.Content);

            sb.AppendLine();

            text = sb.ToString();
            return !string.IsNullOrWhiteSpace(text);
        }


        private bool CanGetChapter(ContentWriterSettings settings, Book book,
            out Section? section, out Chapter? chapter)
        {
            section = null;
            chapter = null;

            if (settings.SectionIndex == null || settings.ChapterIndex == null)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.AiTextWriterMissingChapterIndex,
                    SystemCodesMessages.AiTextWriterMissingChapterIndex);
                return false;
            }

            if (book.Sections != null &&
                settings.SectionIndex > 0 && // The first section is the introduction, so we skip it.
                settings.SectionIndex < book.Sections.Count - 1 && // The last section is the conclusion.
                settings.ChapterIndex >= 0 &&
                settings.SectionIndex < book.Sections.Count &&
                settings.ChapterIndex < book.Sections[settings.SectionIndex.Value].Chapters.Count)
            {
                section = book.Sections![settings.SectionIndex!.Value];
                chapter = section.Chapters[settings.ChapterIndex!.Value];
                return true;
            }

            return false;
        }
    }
}
