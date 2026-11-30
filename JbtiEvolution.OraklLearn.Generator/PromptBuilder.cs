using JbtiEvolution.OraklLearn.Generator.Properties;
using JbtiEvolution.OraklLearn.OpenAI.Models;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Models;
using System.Text;

namespace JbtiEvolution.OraklLearn.Generator
{
    public static class PromptBuilder
    {
        private const int VERBOSITY_LEVEL_2 = 2;
        private const int CHAPTER_CONTENT_LENGTH = 1000;
        private const uint INTRO_OR_CONC_CONTENT_LENGTH = 200;
        private const int MAX_BOOK_TAGS_COUNT = 6;

        private const int SYNTHESIS_SUMMARY_MAX_WORDS = 175;
        private const int SYNTHESIS_INTRODUCTION_MAX_WORDS = 600;
        private const int SYNTHESIS_CONCLUSION_MAX_WORDS = 600;

        private static string ToLanguageName(this string language) => language == "fr" ? "français" : "english";

        // Mark interpolated user, document and model-derived content as data before combining it with instructions.
        // RequestChat applies the boundary again as a safety net for callers outside PromptBuilder.
        private static RequestRoleContent UserData(string content) =>
            new(PromptInjectionProjection.UntrustedData(content), Roles.user);

        internal static List<RequestRoleContent> UseMarkdownForIntroConclusion(string text, string language, SectionKinds kind, uint maxWords)
        {
            if (maxWords > INTRO_OR_CONC_CONTENT_LENGTH)
                maxWords = INTRO_OR_CONC_CONTENT_LENGTH;

            string data = JsonTool.From(new
            {
                text,
                language = language.ToLanguageName(),
                words = maxWords,
                spec = kind == SectionKinds.Conclusion ? Templates.Prompt_UseMarkdownConclusion : string.Empty
            });

            return [new(Templates.Prompt_ContentMarkdown, Roles.system), UserData(data)];
        }

        internal static List<RequestRoleContent> WriteChapterContent(Book book,
            Section section, Chapter chapter, string summary, string language)
        {
            string data = JsonTool.From(new
            {
                book = book.Title,
                section = section.Title,
                chapter = chapter.Title,
                language = language.ToLanguageName(),
                word_count = CHAPTER_CONTENT_LENGTH,
                other_chapters_titles = book.Sections.SelectMany(s => s.Chapters)
                    .Where(c => c != chapter)
                    .Select(c => c.Title)
                    .ToList(),
                summary
            });

            return [new(Templates.Prompt_WriteChapterContent, Roles.system), UserData(data)];
        }

        internal static List<RequestRoleContent> WriteTitleFromText(ContentWriterScope scope, string content, string language)
        {
            string template;

            if (scope == ContentWriterScope.Summary)
                template = Templates.Prompt_WriteTitleBook;
            else if (scope == ContentWriterScope.Chapter)
                template = Templates.Prompt_WriteTitleChapter;
            else
                throw new NotSupportedException($"{typeof(ContentWriterScope).Name}.{scope}");

            string data = JsonTool.From(new
            {
                content,
                language = language.ToLanguageName()
            });

            return [new(template, Roles.system), UserData(data)];
        }

        internal static List<RequestRoleContent> WriteKeywordsFromText(string content, string language)
        {
            string data = JsonTool.From(new
            {
                content,
                language = language.ToLanguageName()
            });

            return [new(Templates.Prompt_WriteKeywords, Roles.system), UserData(data)];
        }

        internal static List<RequestRoleContent> SynthesisBook(ContentWriterScope scope, string text, string language)
        {
            string scopeText1;
            string scopeText2;
            int maxWords;

            if (scope == ContentWriterScope.Summary)
            {
                scopeText1 = Templates.Prompt_SynthesisScopeSummary1;
                scopeText2 = Templates.Prompt_SynthesisScopeSummary2;
                maxWords = SYNTHESIS_SUMMARY_MAX_WORDS;
            }
            else if (scope == ContentWriterScope.Introduction)
            {
                scopeText1 = Templates.Prompt_SynthesisScopeIntroduction1;
                scopeText2 = Templates.Prompt_SynthesisScopeIntroduction2;
                maxWords = SYNTHESIS_INTRODUCTION_MAX_WORDS;
            }
            else if (scope == ContentWriterScope.Conclusion)
            {
                scopeText1 = Templates.Prompt_SynthesisScopeConclusion1;
                scopeText2 = Templates.Prompt_SynthesisScopeConclusion2;
                maxWords = SYNTHESIS_CONCLUSION_MAX_WORDS;
            }
            else
                throw new NotSupportedException($"{typeof(ContentWriterScope).Name}.{scope}");

            string data = JsonTool.From(new
            {
                content = text,
                max_words = maxWords,
                scope1 = scopeText1,
                scope2 = scopeText2
            });

            return [new(Templates.Prompt_SynthesisBook, Roles.system), UserData(data)];
        }

        internal static List<RequestRoleContent> SynthesisChapter(string text, string language)
        {
            string data = JsonTool.From(new
            {
                content = text,
                language = language.ToLanguageName()
            });

            return [new(Templates.Prompt_SynthesisChapter, Roles.system), UserData(data)];
        }

        internal static List<RequestRoleContent> FindKpiExamples(string text, string affirmation, string language)
        {
            string data = JsonTool.From(new
            {
                content = text,
                affirmation,
                language = language.ToLanguageName()
            });

            return [new(Templates.Prompt_FindKpiExamples, Roles.system), UserData(data)];
        }

        internal static List<RequestRoleContent> ContentKpi(string text,
            ContentObjectiveSettings settings, string language, KpiCatalog catalog)
        {
            StringBuilder options = new();

            if (settings.Audience != ContentTunerAudience.None)
                options.AppendLine(Templates.Prompt_ContentKpi_Audience.Replace("%AUDIENCE%", settings.Audience.ToString()));

            if (settings.Language != ContentTunerLanguage.None)
                options.AppendLine(Templates.Prompt_ContentKpi_Language.Replace("%LANGUAGE%", settings.Language.LocalizedName()));

            if (settings.Tone != ContentTunerTone.None)
                options.AppendLine(Templates.Prompt_ContentKpi_Tone.Replace("%TONE%", settings.Tone.ToString()));

            if (settings.WritingType != WritingType.None)
                options.AppendLine(Templates.Prompt_ContentKpi_WritingType.Replace("%WRITING-TYPE%", settings.WritingType.LocalizedName()));

            string prompt = (catalog == KpiCatalog.TextQualityCriteria ? Templates.Prompt_ContentKpi1
                : catalog == KpiCatalog.ReadabilityIndices ? Templates.Prompt_ContentKpi2
                : catalog == KpiCatalog.LegalAspects ? Templates.Prompt_ContentKpi3
                : catalog == KpiCatalog.TruthFacets ? Templates.Prompt_ContentKpi4
                : catalog == KpiCatalog.Markdown ? Templates.Prompt_ContentKpi5
                : throw new NotSupportedException($"{typeof(KpiCatalog).Name}.{catalog}"));

            string data = JsonTool.From(new
            {
                content = text,
                language = language.ToLanguageName(),
                result_language = language.ToLanguageName(),
                options
            });

            return [new(prompt, Roles.system), UserData(data)];
        }

        internal static List<RequestRoleContent> TuneCulture(string text, CultureType culture)
        {
            string data = JsonTool.From(new { content = text, culture = culture.LocalizedName() });
            return [new(Templates.Prompt_TuneCultureMD, Roles.system), UserData(data)];
        }

        internal static List<RequestRoleContent> TuneWritingType(string text, WritingType writingType)
        {
            string data = JsonTool.From(new { type = writingType.LocalizedName(), content = text });
            return [new(Templates.Prompt_TuneWritingTypeMD, Roles.system), UserData(data)];
        }

        public static List<RequestRoleContent> TuneLanguage(string text, ContentTunerLanguage language)
        {
            string lang = language == ContentTunerLanguage.Fr ? "Français" : "English";

            string data = JsonTool.From(new { language = lang, content = text });
            return [new(Templates.Prompt_TuneLanguageMD, Roles.system), UserData(data)];
        }

        public static List<RequestRoleContent> TuneTone(string text, ContentTunerTone tone)
        {
            string data = JsonTool.From(new { tone = tone.ToString(), content = text });
            return [new(Templates.Prompt_TuneToneMD, Roles.system), UserData(data)];
        }

        public static List<RequestRoleContent> TuneAudience(string text, ContentTunerAudience audience)
        {
            string data = JsonTool.From(new { audience = audience.ToString(), content = text });
            return [new(Templates.Prompt_TuneAudienceMD, Roles.system), UserData(data)];
        }

        // TODO here

        public static List<RequestRoleContent> SpellingTextMD(string text)
        {
            string data = JsonTool.From(new { content = text });
            return [new(Templates.Prompt_SpellingTextMd, Roles.system), UserData(data)];
        }

        public static List<RequestRoleContent> TextExpansion(string text, int maxWords, string language, string dataScopes, bool complexLayout)
        {
            string prompt = complexLayout ?
                Templates.Prompt_TextExpansionLayoutComplex : Templates.Prompt_TextExpansionLayoutSimple;

            string data = JsonTool.From(new
            {
                content = text,
                language = language.ToLanguageName(),
                max_words = maxWords,
                data_scope = dataScopes
            });

            return [new(prompt, Roles.system), UserData(data)];
        }

        public static List<RequestRoleContent> TextRefactor(string text, string language, TextLayout layout)
        {
            string prompt = layout == TextLayout.Paragraphs
                ? Templates.Prompt_TextRefactorParagraphs : Templates.Prompt_TextRefactorComplex;

            string data = JsonTool.From(new { content = text, language = language.ToLanguageName() });
            return [new(prompt, Roles.system), UserData(data)];
        }

        public static List<RequestRoleContent> ReviewText(string text, string language, string? kind)
        {
            string prompt = kind == "wordbox" ? Templates.Prompt_ReviewTextWordbox : Templates.Prompt_ReviewText;

            string data = JsonTool.From(new { content = text, language = language.ToLanguageName() });
            return [new(prompt, Roles.system), UserData(data)];
        }

        public static List<RequestRoleContent> SimplifyChapterContent(string text, string language)
        {
            string data = JsonTool.From(new { content = text, language = language.ToLanguageName() });
            return [new(Templates.Prompt_SimplifyAndAdjustConclusion, Roles.system), UserData(data)];
        }

        public static List<RequestRoleContent> ExamIntruder(string text, string language)
        {
            string data = JsonTool.From(new { content = text, language = language.ToLanguageName() });
            return [new(Templates.Prompt_ExamIntruder, Roles.system), UserData(data)];
        }

        public static List<RequestRoleContent> ExamScrambled(string text, string language)
        {
            string data = JsonTool.From(new { content = text, language = language.ToLanguageName() });
            return [new(Templates.Prompt_ExamScrambled, Roles.system), UserData(data)];
        }

        public static List<RequestRoleContent> ExamFlow(string text, int minStages, int maxStages, string language)
        {
            string data = JsonTool.From(new
            {
                content = text,
                language = language.ToLanguageName(),
                min_stages = minStages,
                max_stages = maxStages
            });

            return [new(Templates.Prompt_ExamFlow, Roles.system), UserData(data)];
        }

        public static List<RequestRoleContent> ExamMatrixCategories(string text, int xCount, int yCount, string language)
        {
            string data = JsonTool.From(new
            {
                content = text,
                language = language.ToLanguageName(),
                x_count = xCount,
                y_count = yCount
            });

            return [new(Templates.Prompt_ExamMatrixCategoriesQuestion, Roles.system), UserData(data)];
        }

        public static List<RequestRoleContent> ExamLineLink(string text, int count, string language)
        {
            string data = JsonTool.From(new { content = text, language = language.ToLanguageName(), count });
            return [new(Templates.Prompt_ExamLineLinkQuestions, Roles.system), UserData(data)];
        }

        public static List<RequestRoleContent> ExamFindError(string text, int count, string language)
        {
            string data = JsonTool.From(new { content = text, language = language.ToLanguageName(), count });
            return [new(Templates.Prompt_ExamFindErrorQuestions, Roles.system), UserData(data)];
        }

        public static List<RequestRoleContent> ExamWordBox(string text, int count, string language)
        {
            string data = JsonTool.From(new { content = text, language = language.ToLanguageName(), count });
            return [new(Templates.Prompt_ExamWordBoxQuestion, Roles.system), UserData(data)];
        }

        public static List<RequestRoleContent> FinetuneSubject(string subject, int maxLength)
        {
            string data = JsonTool.From(new { subject, char_count = maxLength });
            return [new(Templates.Prompt_FinetuneSubject, Roles.system), UserData(data)];
        }

        public static List<RequestRoleContent> ExamEasyQuestions(ExamSettings settings, Chapter chapter,
            int choiceCount, int yesnoCount, int textCount, int selectCount)
        {
            string data = JsonTool.From(new
            {
                content = chapter.Content,
                language = settings.Language.ToLanguageName(),
                select_count = selectCount,
                yesno_count = yesnoCount,
                text_count = textCount,
                choices_count = choiceCount,
                chapter_index = chapter.Index,
                chapter_name = chapter.Title
            });

            return [new(Templates.Prompt_ExamEasyQuestions, Roles.system), UserData(data)];
        }

        public static List<RequestRoleContent> PromptTagAcronyms(Book book, Section section, Chapter chapter, string text)
        {
            string data = JsonTool.From(new
            {
                subject = book.Title,
                title = $"{section.Title}, {chapter.Title}",
                content = text
            });

            return [new(Templates.Prompt_TagAcronyms, Roles.system), UserData(data)];
        }

        public static List<RequestRoleContent> PromptExternalBookSource(
           BookSettings settings, string bookTitle, string sectionTitle, string chapterTitle,
           string content, int maxExternalReferences)
        {
            string data = JsonTool.From(new
            {
                chapter_content = content,
                book_title = bookTitle,
                section_title = sectionTitle,
                chapter_title = chapterTitle,
                language = settings.Language.ToLanguageName(),
                max_count = maxExternalReferences
            });

            return [new(Templates.Prompt_ExternalBookSource, Roles.system), UserData(data)];
        }

        private static bool ShouldAddConstraints(RequestBookConstraints? constraints, out string? list)
        {
            if (constraints == null)
            {
                list = null;
                return false;
            }

            StringBuilder sb = new();

            if (!string.IsNullOrWhiteSpace(constraints.Location))
                sb.AppendLine($"- {Templates.Prompt_ScopeLocation.Replace("%LOCATION%", constraints.Location)}");

            if (!string.IsNullOrWhiteSpace(constraints.Job))
                sb.AppendLine($"- {Templates.Prompt_ScopeJob.Replace("%JOB%", constraints.Job)}");

            if (!string.IsNullOrWhiteSpace(constraints.Period))
                sb.AppendLine($"- {Templates.Prompt_ScopePeriod.Replace("%PERIOD%", constraints.Period)}");

            if (!string.IsNullOrWhiteSpace(constraints.Audience))
                sb.AppendLine($"- {Templates.Prompt_ScopeAudience.Replace("%AUDIENCE%", constraints.Audience)}");

            list = sb.ToString();
            return list.Length > 0;
        }

        public static (List<RequestRoleContent>, List<RequestRoleContent>)
            PromptIntroConclusion(Book book, string scope, string noScope, BookSettings settings)
        {
            StringBuilder inclusions = new();
            book.Sections.Take(new Range(1, book.Sections.Count - 1)).ToList()
                .ForEach(s => inclusions.AppendLine($"- {s.Title}"));

            StringBuilder extensions = new();
            if (ShouldAddConstraints(settings.Constraints, out string? list))
                extensions.AppendLine(list);

            string data = JsonTool.From(new
            {
                scope,
                subject = book.Title,
                inclusions = inclusions.ToString(),
                extensions = extensions.ToString(),
                excluded_scope = noScope,
                language = settings.Language.ToLanguageName()
            });

            List<RequestRoleContent> initPrompts =
                [new(Templates.Prompt_IntroConclusion, Roles.system), UserData(data)];

            List<RequestRoleContent> nextPrompts =
                [new(Templates.Prompt_IntroConclusionNext, Roles.system)];

            return (initPrompts, nextPrompts);
        }

        public static List<RequestRoleContent> BookStructure(BookSettings settings)
        {
            StringBuilder extensions = new();

            if (settings.Verbosity > VERBOSITY_LEVEL_2)
                extensions.AppendLine(Templates.Prompt_BookStructure_Ext);

            if (ShouldAddConstraints(settings.Constraints, out string? list))
                extensions.AppendLine(list);

            string data = JsonTool.From(new
            {
                chapter_count = settings.ChapterCount,
                subject = settings.GetFormattedSubject(),
                perspective = FormatPerspective(settings.GetPerspective()),
                skill = FormatSkill(settings.GetSkill()),
                language = settings.GetLanguage(),
                extension = extensions.ToString()
            });

            return [new(Templates.Prompt_BookStructure, Roles.system), UserData(data)];
        }

        private static string FormatSkill(Skills skills) => skills switch
        {
            Skills.Beginner => Templates.Beginner,
            Skills.Intermediate => Templates.Intermediate,
            Skills.Advanced => Templates.Advanced,
            _ => Templates.Intermediate,
        };

        private static string FormatPerspective(Perspectives perspectives) => perspectives switch
        {
            Perspectives.Neutral => Templates.Neutral,
            Perspectives.Positive => Templates.Positive,
            Perspectives.Negative => Templates.Negative,
            _ => Templates.Neutral,
        };

        public static List<RequestRoleContent> BookStructureExtendChapterAndRelated(BookSettings settings,
            int chapterCount, int sectionCount, string inclusion, string exclusion)
        {
            StringBuilder extensions = new();

            if (settings.Verbosity > VERBOSITY_LEVEL_2)
                extensions.AppendLine(Templates.Prompt_BookStructure_Ext);

            if (ShouldAddConstraints(settings.Constraints, out string? list))
                extensions.AppendLine(list);

            string data = JsonTool.From(new
            {
                chapter_count = chapterCount,
                section_count = sectionCount,
                perspective = FormatPerspective(settings.GetPerspective()),
                skill = FormatSkill(settings.GetSkill()),
                extension = extensions.ToString(),// Level 3 includes examples, studies, standards, laws, etc.
                inclusion,
                exclusion
            });

            return [new(Templates.Prompt_DeeperStructure_Extended, Roles.system), UserData(data)];
        }

        public static List<RequestRoleContent> DeeperStructure(BookSettings settings, string inclusion, string exclusion)
        {
            StringBuilder extensions = new();

            if (settings.Verbosity > VERBOSITY_LEVEL_2)
                extensions.AppendLine(Templates.Prompt_BookStructure_Ext);

            if (ShouldAddConstraints(settings.Constraints, out string? list))
                extensions.AppendLine(list);

            string data = JsonTool.From(new
            {
                chapter_count = settings.ChapterCount,
                subject = settings.GetFormattedSubject(),
                inclusion,
                exclusion,
                perspective = FormatPerspective(settings.GetPerspective()),
                skill = FormatSkill(settings.GetSkill()),
                extension = extensions.ToString() // Level 3 includes examples, studies, standards, laws, etc.
            });

            return [new(Templates.Prompt_DeeperStructure, Roles.system), UserData(data)];
        }

        public static List<RequestRoleContent> OptimizeChapterContent(Chapter chapter, string language)
        {
            string data = JsonTool.From(new
            {
                language = language.ToLanguageName(),
                content = chapter.Content!
            });

            return [new(Templates.Prompt_OptimizeChapterContent, Roles.system), UserData(data)];
        }

        public static List<RequestRoleContent> SectionQuiz(BookSettings userSettings, SystemSettings systemSettings,
            Section section, int estimatedQuestionCount)
        {
            StringBuilder sb = new();
            section.Chapters.ToList().ForEach(chapter =>
            {
                sb.AppendLine($"# {chapter.Title}");
                sb.AppendLine();
                sb.AppendLine(chapter.Content);
            });

            int questionCount = (estimatedQuestionCount < systemSettings.SectionQuizQuestionCount) ?
                estimatedQuestionCount : systemSettings.SectionQuizQuestionCount;

            string data = JsonTool.From(new
            {
                section = sb.ToString(),
                language = userSettings.Language.ToLanguageName(),
                question_count = questionCount,
                multiple_answers = systemSettings.SectionQuizAnswerCount
            });

            return [new(Templates.Prompt_GenerateSectionQuiz, Roles.system), UserData(data)];
        }

        public static string GenerateVisual(string description)
        {
            return Templates.Prompt_GenerateVisual.Replace("%DESCRIPTION%", description);
        }

        public static List<RequestRoleContent> GetBookTags(Book book, BookSettings settings)
        {
            string data = JsonTool.From(new
            {
                subject = book.Title,
                chapter_titles = book.Sections.SelectMany(s => s.Chapters).Select(c => c.Title).ToList(),
                language = settings.Language.ToLanguageName(),
                count = MAX_BOOK_TAGS_COUNT
            });

            return [new(Templates.Prompt_BookTags, Roles.system), UserData(data)];
        }

        public static List<RequestRoleContent> SummarizeChapterForImage(Chapter chapter)
        {
            string data = JsonTool.From(new { content = chapter.Content });
            return [new(Templates.Prompt_ResumeChapterForImage, Roles.system), UserData(data)];
        }

        public static (List<RequestRoleContent>, List<RequestRoleContent>)
            GenerateChapterContent(Book book, Section section, Chapter chapter, BookSettings settings)
        {
            // Get the chapter titles except for the context one.
            // We will ask ChatGPT not to reference the topics of the other chapters.
            StringBuilder exclusions = new();
            StringBuilder inclusions = new();

            foreach (Section s in book.Sections)
            {
                if (s != section)
                    exclusions.AppendLine($"- {s.Title} ");

                foreach (Chapter c in s.Chapters)
                {
                    // We do not exclude the one for which we want to generate the content
                    if (c != chapter)
                        exclusions.AppendLine($"- {c.Title} ");
                    else
                    {
                        inclusions.AppendLine($"- {c.Title}");
                        c.RelatedContents?.ToList().ForEach(rc => inclusions.AppendLine($"- {rc}"));
                    }
                }
            }

            StringBuilder extensions = new();
            if (ShouldAddConstraints(settings.Constraints, out string? list))
                extensions.AppendLine(list);

            string data = JsonTool.From(new
            {
                title = chapter.Title,
                subject = settings.GetFormattedSubject(),
                inclusions = inclusions.ToString(),
                exclusions = exclusions.ToString(),
                extensions = extensions.ToString(),
                language = settings.Language.ToLanguageName()
            });

            List<RequestRoleContent> initPrompts =
                [new(Templates.Prompt_GenerateChapterInit, Roles.system), UserData(data)];

            List<RequestRoleContent> nextPrompts =
                [new(Templates.Prompt_GenerateChapterNext, Roles.system)];

            return (initPrompts, nextPrompts);
        }

        public static List<RequestRoleContent> GenerateBookResume(Book book, BookSettings settings)
        {
            string data = JsonTool.From(new
            {
                title = book.Title,
                subject = settings.GetFormattedSubject(),
                chapters = book.Sections.SelectMany(s => s.Chapters).Select(c => c.Title).ToList(),
                language = settings.Language.ToLanguageName()
            });

            return [new(Templates.Prompt_GenerateBookResume, Roles.system), UserData(data)];
        }

        public static List<RequestRoleContent> GenerateBookSuject(string inclusions, string exclusions)
        {
            string data = JsonTool.From(new { inclusions, exclusions });
            return [new(Templates.Prompt_GenerateBookSubject, Roles.system), UserData(data)];
        }

        public static List<RequestRoleContent> GenerateBookKeywords(string inclusions, string exclusions)
        {
            string data = JsonTool.From(new { inclusions, exclusions });
            return [new(Templates.Prompt_GenerateBookKeywords, Roles.system), UserData(data)];
        }

        public static List<RequestRoleContent> GenerateBookTitle(Book book, BookSettings settings)
        {
            string data = JsonTool.From(new
            {
                subject = settings.GetFormattedSubject(),
                chapter_titles = book.Sections.SelectMany(s => s.Chapters).Select(c => c.Title).ToList(),
            });

            return [new(Templates.Prompt_GenerateBookTitle, Roles.system), UserData(data)];
        }
    }
}
