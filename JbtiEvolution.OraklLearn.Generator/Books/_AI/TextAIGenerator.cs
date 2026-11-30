using JbtiEvolution.OraklLearn.Inference;
using JbtiEvolution.OraklLearn.OpenAI.Models;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace JbtiEvolution.OraklLearn.Generator.Books
{
    public class TextAIGenerator
    {
        private const string JSON_TAG = "```json";
        private const double MinimumSourceWordRetention = 0.98;
        private static readonly Regex ValidAcronymTagRegex = new(
            @"\[\[acr def=(?<definition>[^\]\r\n]+)\]\](?<acronym>[^\r\n]+?)\[\[/acr\]\]",
            RegexOptions.CultureInvariant);
        private static readonly Regex AcronymMarkupResidueRegex = new(@"\[\[|\]\]|\{\{|\}\}", RegexOptions.CultureInvariant);
        private static readonly Regex WordRegex = new(@"[\p{L}\p{N}]+", RegexOptions.CultureInvariant);
        private static readonly Regex UnexpectedScriptRegex = new(
            @"[\u0400-\u052F\u0530-\u058F\u0590-\u08FF\u0900-\u1FFF\u2E80-\uD7FF\uF900-\uFAFF\uFE30-\uFE6F\uFF00-\uFFEF]",
            RegexOptions.CultureInvariant);

        private readonly SystemSettings _systemSettings;
        private readonly BookSettings _bookSettings;
        private readonly ITracable _tracer;
        private readonly IInferenceScopes _inference;
        private readonly CancellationToken _cancellationToken;

        public TextAIGenerator(SystemSettings systemSettings, BookSettings bookSettings,
            ITracable tracer, IInferenceScopes inference, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(systemSettings);
            ArgumentNullException.ThrowIfNull(bookSettings);
            ArgumentNullException.ThrowIfNull(tracer);
            ArgumentNullException.ThrowIfNull(inference);
            ArgumentNullException.ThrowIfNull(cancellationToken);

            _systemSettings = systemSettings;
            _bookSettings = bookSettings;
            _tracer = tracer;
            _inference = inference;
            _cancellationToken = cancellationToken;
        }


        /// <summary>
        /// Attempt to generate the content of a chapter based on the complexity defined for the
        /// desired book style.
        /// </summary>
        public bool CanGenerateChapterContent(Book book, Section section, Chapter chapter, SectionKinds kind)
        {
            // For the introduction and conclusion, identify in-scope and out-of-scope to avoid having
            // a conclusion in the introduction and vice versa.
            string scope = kind.ToString();
            string? noScope = null;

            if (kind == SectionKinds.Introduction)
                noScope = SectionKinds.Conclusion.ToString();
            else if (kind == SectionKinds.Conclusion)
                noScope = SectionKinds.Introduction.ToString();


            List<RequestRoleContent> initPrompts;
            List<RequestRoleContent> nextPrompts;

            int max;

            if (kind == SectionKinds.Content)
            {
                (initPrompts, nextPrompts) = PromptBuilder.GenerateChapterContent(book, section, chapter, _bookSettings);
                max = _bookSettings.GetTextGenerationIterationCount();
            }
            else
            {
                (initPrompts, nextPrompts) = PromptBuilder.PromptIntroConclusion(book, scope, noScope!, _bookSettings);

                // A too long introduction can forces AI to conclude the text.
                // It would be weird to have a conclusion inside an introduction!
                // It's more efficient to keep a short introduction.
                max = Math.Min(_bookSettings.GetTextGenerationIterationCount(), 2); // Top to 2
            }

            int fragmentTokens = _systemSettings.ContentMaxTokens / (_bookSettings.GetTopGenerationIterationCount() + 1);


            List<RequestRoleContent> prompts = initPrompts;
            StringBuilder text = new();
            int step = 1;

            // Generate one block of paragraphs at a time so that ChatGPT can continue composing the text while
            // considering the context of the discussion. That is, the entirety of all generated paragraphs.
            while (step <= max)
            {
                // A new text generation iteration begins...
                _tracer.TraceEvent(Severity.Information, SystemCodes.GenerateChapterStepCount,
                    string.Format(SystemCodesMessages.GenerateChapterStepCount, step, max), chapter.TaskId);

                IncomeUsage usage = new();

                // Invoke the request for {ParagraphCount} new paragraphs.
                if (!RequestAI(prompts, usage, fragmentTokens, out string? content))
                {
                    chapter.Usage.Content += usage;
                    return false;
                }

                chapter.Usage.Content += usage;

                // Add the discussion history, including ChatGPT's response.
                prompts.Add(new RequestRoleContent(content!, Roles.assistant));
                prompts.AddRange(nextPrompts);

                // Add the received text to the buffer
                text.AppendLine(content!.Trim());
                text.AppendLine();

                step++;
            }

            chapter.Content = text.ToString().Trim();
            return true;
        }


        /// <summary>
        /// Generate a quiz at the end of each section.
        /// </summary>
        public bool CanGenerateSectionQuiz(Book book)
        {
            _tracer.TraceEvent(Severity.Information, SystemCodes.CanGenerateSectionQuiz, SystemCodesMessages.CanGenerateSectionQuiz);

            foreach (Section section in book.Sections)
            {
                // Do not create a quiz for the introduction and conclusion.
                if (section == book.Sections.First() ||
                    section == book.Sections.Last())
                    continue;

                int estimatedQuestionCount = section.Chapters.Count * 3;
                var prompts = PromptBuilder.SectionQuiz(_bookSettings, _systemSettings, section, estimatedQuestionCount);

                if (!RequestAI(prompts, book.Usage.ChapterTitles, _systemSettings.DefaultMaxTokens,
                    out string? content, frequencyPenalty: 0, presencePenalty: 0,
                    outputFormat: LlmOutputFormat.Json))
                    return false;

                try
                {
                    // Accept only the expected JSON contract; prose, unknown properties and malformed payloads fail closed.
                    if (!LlmOutputGuard.TryParseStrictJson<Quiz>(content!, out Quiz? quiz))
                    {
                        _tracer.TraceEvent(Severity.Error, SystemCodes.GenerateQuizMissingJsonPartFromContent,
                            SystemCodesMessages.MissingJsonPartFromContent, section.TaskId);
                        return false;
                    }

                    // Prevent incomplete model output from being persisted as a usable quiz.
                    if (quiz?.Questions is not { Count: > 0 } ||
                        quiz.Questions.Any(question => string.IsNullOrWhiteSpace(question.Text) ||
                            question.Answers.Count == 0 ||
                            question.Answers.Any(answer => string.IsNullOrWhiteSpace(answer.Text))))
                    {
                        _tracer.TraceEvent(Severity.Error, SystemCodes.MissingSectionQuestionsFromJson,
                            SystemCodesMessages.MissingSectionQuestionsFromJson, section.TaskId);
                        return false;
                    }

                    RandomizeAnswers(quiz);
                    section.Quiz = quiz;
                }
                catch (JsonException ex)
                {
                    _tracer.TraceEvent(Severity.Error, SystemCodes.GenerateQuizConvertJsonException,
                        string.Format(SystemCodesMessages.GenerateQuizConvertJsonException, ex.Message), section.TaskId);
                    return false;
                }
            }

            return true;
        }


        /// <summary>
        /// For content chapters (neither intro nor conclusion), attempt to list a few external sources
        /// related to the chapter's content.
        /// </summary>
        public bool CanListExternalBookSources(Guid jobId, Book book, Section section, Chapter chapter,
            int maxExternalReferences)
        {
            _tracer.TraceEvent(Severity.Information, SystemCodes.CanListExternalBookSources,
               SystemCodesMessages.CanListExternalBookSources, chapter.TaskId);

            const string TITLE = "title=";
            const string PARUTION = "parution=";
            const string PUBLISHER = "publisher=";
            const string AUTHOR = "author=";
            const string PROVIDER = "provider=";
            const string KIND = "kind=";

            var prompt = PromptBuilder.PromptExternalBookSource(_bookSettings, book.Title!,
                section.Title, chapter.Title, chapter.Content!, maxExternalReferences);

            if (!RequestAI(prompt, chapter.Usage.Content, 1000, out string? content, topP: 0.9F, Temperature: 0.20F))
                return false;


            List<ExternalSourceReference> sources = [];
            List<List<string>> references = content!.Split('\n', StringSplitOptions.None).SplitByEmptyLine();

            foreach (List<string> lines in references)
            {
                var source = new ExternalSourceReference();

                foreach (string line in lines)
                    if (line.StartsWith(TITLE))
                    {
                        string v = line[TITLE.Length..].Trim();
                        if (v != "") source.Title = v;
                    }
                    else if (line.StartsWith(PARUTION))
                    {
                        string v = line[PARUTION.Length..].Trim();
                        if (v != "") source.ParutionDate = v;
                    }
                    else if (line.StartsWith(PUBLISHER))
                    {
                        string v = line[PUBLISHER.Length..].Trim();
                        if (v != "") source.Publisher = v;
                    }
                    else if (line.StartsWith(KIND))
                    {
                        string v = line[KIND.Length..].Trim();
                        if (v != "") source.Kind = v;
                    }
                    else if (line.StartsWith(PROVIDER))
                    {
                        string v = line[PROVIDER.Length..].Trim();
                        if (v != "") source.Provider = v;
                    }
                    else if (line.StartsWith(AUTHOR))
                    {
                        string v = line[AUTHOR.Length..].Trim();
                        if (v != "") source.Authors.Add(v);
                    }

                if (!string.IsNullOrWhiteSpace(source.Title))
                    sources.Add(source);
                else
                    // If the title is not provided, log as information rather than an error.
                    // It is deemed unnecessary to halt book generation for an incomplete external resource.
                    _tracer.TraceEvent(Severity.Information, SystemCodes.MissingExternalSourceTitle,
                        SystemCodesMessages.MissingExternalSourceTitle);
            }

            chapter.ExternalReferences = [.. sources];
            return true;
        }


        /// <summary>
        /// Attempt to generate keywords that represent the content of the book.
        /// </summary>
        public bool CanGenerateBookTags(Book book)
        {
            var prompts = PromptBuilder.GetBookTags(book, _bookSettings);

            if (!RequestAI(prompts, book.Usage.Tags, _systemSettings.TagsTokens, out string? content,
                outputFormat: LlmOutputFormat.Json))
                return false;

            try
            {
                // Persist tags only after strict parsing and validation of every item.
                if (!LlmOutputGuard.TryParseStrictJson<Tags>(content!, out Tags? tags))
                {
                    _tracer.TraceEvent(Severity.Error, SystemCodes.MissingTagFromJson1,
                        SystemCodesMessages.MissingTagFromJson);
                    return false;
                }

                if (tags?.Items is { Length: > 0 } items &&
                    items.All(item => !string.IsNullOrWhiteSpace(item)))
                {
                    book.Tags = items;
                    return true;
                }

                _tracer.TraceEvent(Severity.Error, SystemCodes.MissingTagFromJson1,
                        SystemCodesMessages.MissingTagFromJson);
                return false;
            }
            catch (JsonException ex)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.CanGenerateBookTagsConvertJsonException,
                    string.Format(SystemCodesMessages.CanGenerateBookTagsConvertJsonException, ex.Message));
                return false;
            }
        }


        /// <summary>
        /// Attempt to generate the book title with ChatGPT based on chapter titles.
        /// </summary>
        public bool CanGenerateBookTitle(Book book)
        {
            var prompts = PromptBuilder.GenerateBookTitle(book, _bookSettings);

            if (!RequestAI(prompts, book.Usage.Title, _systemSettings.BookTitleTokens, out string? title))
                return false;

            book.Title = title!;
            return true;
        }


        /// <summary>
        /// Attempt to generate a book summary with ChatGPT based on the subject and chapter titles.
        /// </summary>
        public bool CanGenerateBookResume(Book book)
        {
            var prompts = PromptBuilder.GenerateBookResume(book, _bookSettings);

            if (!RequestAI(prompts, book.Usage.Summary, _systemSettings.BookResumeTokens, out string? content))
                return false;

            book.Summary = content!;
            return true;
        }


        /// <summary>
        /// Attempt to list keywords with ChatGPT to summarize the text of a chapter.
        /// The summary will be used to generate an image representing this chapter.
        /// </summary>
        public bool CanSummarizeChapter(Chapter chapter)
        {
            _tracer.TraceEvent(Severity.Information, SystemCodes.ExtractingChapterKeywords,
                SystemCodesMessages.ExtractingChapterKeyWords, chapter.TaskId);

            var prompts = PromptBuilder.SummarizeChapterForImage(chapter);

            if (!RequestAI(prompts, chapter.Usage.Resume, _systemSettings.ChapterResumeTokens,
                out string? content, Temperature: 1.2F, topP: 0.5F))
                return false;

            chapter.Summary = content!;
            return true;
        }

        internal bool CanUseMarkdown(Chapter chapter, SectionKinds kind)
        {
            _tracer.TraceEvent(Severity.Information,
                SystemCodes.CanUseMarkdown, SystemCodesMessages.CanUseMarkdown, chapter.TaskId);

            var prompts = PromptBuilder.UseMarkdownForIntroConclusion(chapter.Content!, _bookSettings.Language, kind, _systemSettings.MaxWordsIntroConclusion);

            if (!RequestAI(prompts, chapter.Usage.ContentSpellingCheck, _systemSettings.ContentMaxTokens,
                out string? content, Temperature: 0.3F, topP: 1, frequencyPenalty: 0, presencePenalty: 0))
                return false;

            if (content!.Length < 100)
            {
                _tracer.TraceEvent(Severity.Information, SystemCodes.CanUseMarkdownIncomplete,
                    SystemCodesMessages.CanUseMarkdownIncomplete);
                return false;
            }

            chapter.Content = content!;
            return true;
        }

        public bool CanOptimizeChapterContent(Chapter chapter)
        {
            _tracer.TraceEvent(Severity.Information,
                SystemCodes.CanOptimizeChapterContent, SystemCodesMessages.CanOptimizeChapterContent, chapter.TaskId);

            var prompts = PromptBuilder.OptimizeChapterContent(chapter, _bookSettings.Language);

            if (!RequestAI(prompts, chapter.Usage.ContentSpellingCheck, _systemSettings.ContentMaxTokens,
                out string? content, Temperature: 0.3F, topP: 1, frequencyPenalty: 0, presencePenalty: 0))
                return false;

            chapter.Content = content!;
            return true;
        }


        /// <summary>
        /// Tag acronyms with markers. This will be used to display a hint above the acronym code 
        /// to show its definition.
        /// </summary>
        public bool CanTagAcronyms(Book book, Section section, Chapter chapter)
        {
            _tracer.TraceEvent(Severity.Information, SystemCodes.CanTagAcronyms,
                SystemCodesMessages.CanTagAcronyms, chapter.TaskId);

            // Earlier rewriting stages are not allowed to own acronym markup. Restore their text before
            // asking the dedicated tagging pass to add the final markup.
            string sourceContent = RestorePrematureAcronymTags(chapter.Content!);
            var prompt = PromptBuilder.PromptTagAcronyms(book, section, chapter, sourceContent);

            if (!RequestAI(prompt, chapter.Usage.ContentOptimization, _systemSettings.ContentMaxTokens, out string? content,
                Temperature: 0F, topP: 1F, frequencyPenalty: 0F, presencePenalty: 0F))
                return false;

            // Acronym tagging is a lossless transformation. Do not let a malformed or rewritten model
            // response replace the chapter; keeping the untagged source is safer for publication.
            if (!IsValidAcronymTagging(content!))
            {
                _tracer.TraceEvent(Severity.Advisor, SystemCodes.InvalidAcronymDetected, SystemCodesMessages.InvalidAcronymDetected, chapter.TaskId);
                chapter.Content = sourceContent;
                return true;
            }

            chapter.Content = content!;
            return true;
        }


        private static bool IsValidAcronymTagging(string content)
        {
            if (string.IsNullOrWhiteSpace(content) || UnexpectedScriptRegex.IsMatch(content))
                return false;

            string withoutValidTags = ValidAcronymTagRegex.Replace(content, string.Empty);
            if (AcronymMarkupResidueRegex.IsMatch(withoutValidTags))
                return false;

            return true;
        }


        /// <summary>
        /// Simplify the text to make it easier to read.
        /// An introduction or a conclusion chapter can not contain a conclusion paragraph.
        /// </summary>
        public bool CanSimplifyChapterContent(Chapter chapter, SectionKinds kind)
        {
            _tracer.TraceEvent(Severity.Information, SystemCodes.CanSimplifyChapterContent,
                SystemCodesMessages.CanSimplifyChapterContent, chapter.TaskId);

            var prompts = PromptBuilder.SimplifyChapterContent(chapter.Content!, _bookSettings.Language);

            if (!RequestAI(prompts, chapter.Usage.ContentSpellingCheck, _systemSettings.ContentMaxTokens,
                out string? content, Temperature: 0.3F, topP: 1, frequencyPenalty: 0, presencePenalty: 0))
                return false;

            chapter.Content = content!;
            return true;
        }

        /// <summary>
        /// The book flow adds acronym tags only after audio and image generation. If an earlier
        /// rewriting model adds one despite its instructions, restore the explicit definition so
        /// the final acronym-tagging step remains the single source of that markup.
        /// </summary>
        private static string RestorePrematureAcronymTags(string content)
        {
            return Regex.Replace(content,
                @"\[\[acr def=(?<definition>.*?)\]\](?<acronym>.*?)\[\[/acr\]\]",
                match =>
                {
                    string definition = match.Groups["definition"].Value;
                    string acronym = match.Groups["acronym"].Value;
                    string prefix = content[..match.Index];

                    // A rewriting model commonly turns "definition (ACR)" into
                    // "definition ([[acr ...]]ACR[[/acr]])". Restore only the acronym
                    // in that case to avoid duplicating the visible definition.
                    if (prefix.EndsWith($"{definition} (", StringComparison.Ordinal) ||
                        prefix.EndsWith($"{definition} ", StringComparison.Ordinal))
                        return acronym;

                    return $"{definition} ({acronym})";
                }, RegexOptions.Singleline);
        }


        /// <summary>
        /// Validate with OpenAI's moderation service to detect if the subject provided by 
        /// the user violates content policies.
        /// </summary>
        public bool IsSubjectPoliciesCompliance()
        {
            _tracer.TraceEvent(Severity.Information, SystemCodes.SubjectContentPolicyCheck,
                SystemCodesMessages.SubjectContentPolicyCheck);

            List<string> userData = new([_bookSettings.GetFormattedSubject()]);

            _bookSettings.Sections!.ToList().ForEach(s =>
            {
                userData.Add(s.Title);
                s.Chapters?.ToList().ForEach(c =>
                {
                    userData.Add(c.Title);

                    if (c.RelatedContents?.Count > 0)
                        userData.AddRange(c.RelatedContents!);
                });
            });

            return CheckModerationCompliance(userData).Result;
        }


        /// <summary>
        /// Make a request to ChatGPT.
        /// </summary>
        private bool RequestAI(List<RequestRoleContent> prompts, IncomeUsage usage, int tokens,
            out string? content, float? Temperature = null, float? topP = null,
            float? frequencyPenalty = null, float? presencePenalty = null,
            LlmOutputFormat outputFormat = LlmOutputFormat.Text)
        {
            var request = new RequestChat(_inference.LongContentChat.Model, prompts)
            {
                Count = 1,
                MaxTokens = tokens,
                Temperature = Temperature ?? _bookSettings.GetTemperature(),
                TopP = topP ?? _bookSettings.GetTopP(),
                FrequencyPenalty = frequencyPenalty ?? 1F,
                PresencePenalty = presencePenalty ?? 1F,
                OutputFormat = outputFormat
            };

            string methodName = MethodBase.GetCurrentMethod()?.Name ?? "RequestAI";

            (string? contentOut, IncomeUsage? usageOut) = _inference.LongContentChat
                .CompleteChat(request, methodName, _cancellationToken).GetAwaiter().GetResult();

            if (usageOut != null && contentOut != null)
            {
                usage.Increment(usageOut!);
                content = contentOut!;
                return true;
            }

            content = null;
            return false;
        }


        /// <summary>
        /// Shuffle the answers so that the correct answers are in different positions 
        /// within the answer choices.
        /// </summary>
        private void RandomizeAnswers(Quiz? quiz)
        {
            foreach (var question in quiz!.Questions)
            {
                int[] indexes = Helpers.RandomValues(question.Answers.Count);

                var answers = question.Answers;
                question.Answers = [];

                for (int i = 0; i < answers.Count; i++)
                    question.Answers.Add(answers[indexes[i]]);
            }
        }


        private async Task<bool> CheckModerationCompliance(IEnumerable<string> userData)
        {
            string methodName = MethodBase.GetCurrentMethod()?.Name ?? "IsSubjectPoliciesCompliance";

            using SemaphoreSlim semaphore = new(20); // limit to 20 concurrent tasks
            var tasks = new List<Task<bool>>();
            bool violationDetected = false;
            var lockObj = new object();

            foreach (string data in userData)
            {
                await semaphore.WaitAsync();

                tasks.Add(Task.Run(async () =>
                {
                    try
                    {
                        var response = await _inference.Moderation.ModerateContent(new RequestModeration(data), methodName, _cancellationToken);

                        if (response?.Results?.Any(r => r.Flagged) == true &&
                            response?.Results?.Any(re => re.Scores.AnyGreaterThan(0.60)) == true)
                        {
                            lock (lockObj)
                            {
                                if (!violationDetected)
                                {
                                    violationDetected = true;

                                    _tracer.TraceEvent(Severity.Error, SystemCodes.SubjectContentPolicyViolation,
                                        SystemCodesMessages.SubjectContentPolicyViolation);

                                    response!.Results!.ForEach(r => _tracer.TraceEvent(Severity.Error,
                                        SystemCodes.SubjectContentPolicyViolation,
                                        string.Format(SystemCodesMessages.SubjectContentPolicyViolationScore, r)));
                                }
                            }

                            return false;
                        }

                        return true;
                    }
                    finally
                    {
                        semaphore.Release();
                    }
                }));
            }

            var results = await Task.WhenAll(tasks);
            return results.All(r => r); // false if any violation was detected
        }
    }
}
