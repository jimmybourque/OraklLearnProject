using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.ContentRevisionComparing;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    [DebuggerDisplay("{Title}, Sections={Sections.Count}")]
    public class Book : ContentRevision
    {
        const int INTRO_AND_CONCLUSION_COUNT = 2;

        /// <summary>
        /// Nullable for old book compatibility. New books should have this property set.
        /// </summary>
        [ComparingDisplayName(nameof(ComparingDisplay.AuthorInfo), typeof(ComparingDisplay))]
        public AuthorInfo? AuthorInfo { get; set; }

        [ComparingDisplayName(nameof(ComparingDisplay.Bid), typeof(ComparingDisplay))]
        public Guid Bid { get; set; }

        [ComparingDisplayName(nameof(ComparingDisplay.Language), typeof(ComparingDisplay))]
        public string Language { get; set; }

        [ComparingDisplayName(nameof(ComparingDisplay.Created), typeof(ComparingDisplay))]
        public DateTime Created { get; set; }

        [ComparingDisplayName(nameof(ComparingDisplay.Title), typeof(ComparingDisplay))]
        public string? Title { get; set; }

        [ComparingDisplayName(nameof(ComparingDisplay.Image), typeof(ComparingDisplay))]
        public StorageUri? ImageUri { get; set; }

        [ComparingDisplayName(nameof(ComparingDisplay.Summary), typeof(ComparingDisplay))]
        public string? Summary { get; set; }

        [ComparingIgnore]
        public StorageUri? AudioSummaryUri { get; set; }

        [ComparingDisplayName(nameof(ComparingDisplay.Sections), typeof(ComparingDisplay))]
        public List<Section> Sections { get; set; } = [];

        [ComparingIgnore]
        public BookUsage Usage { get; set; } = new();

        [ComparingDisplayName(nameof(ComparingDisplay.Tags), typeof(ComparingDisplay))]
        public string[] Tags { get; set; } = [];

        [ComparingIgnore]
        public StorageUri? AudioUri { get; set; }

        [ComparingIgnore]
        public StorageUri? AudioTitleUri { get; set; }

        /// <summary>
        /// Reference to the generated EPUB publication, when it is available.
        /// </summary>
        [ComparingIgnore]
        public StorageUri? EpubUri { get; set; }

        [ComparingIgnore]
        public TimeSpan ReadingTime
        {
            get => new(Sections.Sum(s => s.Chapters.Sum(c => c.ReadingTime.Ticks)));
        }

        [ComparingIgnore]
        public string KeyWords => string.Join(", ", Tags);

        [ComparingIgnore]
        public string LabelTags
        {
            get
            {
                // Function to convert to "Title Case" (first letter of each word in uppercase)
                TextInfo textInfo = CultureInfo.CurrentCulture.TextInfo;

                int index = 1;

                return string.Join(" ", Tags.Select(word =>
                {
                    index++;

                    // If the word contains spaces, convert each word to Title Case
                    if (word.Contains(' '))
                    {
                        word = textInfo.ToTitleCase(word);
                        word = word.Replace(" ", ""); // Remove spaces after conversion
                    }
                    else
                        word = textInfo.ToTitleCase(word);

                    return $"#<span id=\"hashtag{index}\">" + word + "</span>";
                }));
            }
        }

        [DebuggerDisplay("Total={Total.TotalTokens}, Prompt={Total.PromptTokens}, Completion={Total.CompletionTokens}")]
        public class BookUsage
        {
            public IncomeUsage Title { get; set; } = new();
            public IncomeUsage ChapterTitles { get; set; } = new();
            public IncomeUsage Summary { get; set; } = new();
            public IncomeUsage Tags { get; set; } = new();
            public IncomeUsage Total => Title + Summary + ChapterTitles + Tags;
        }


        /// <summary>
        /// Ensure that all values comply with policies.
        /// </summary>
        public virtual ValidationMessage[] Valid(ModelPoliciesBookSettings policies)
        {
            List<ValidationMessage> messages = [];

            if (string.IsNullOrWhiteSpace(Title)
                || Title.Length < policies.TitleLength.Minimum
                || Title.Length > policies.TitleLength.Maximum)
            {
                messages.Add(new ValidationMessage(TypesCodes.Model_BookTitleLengthPolicy,
                    string.Format(TypesMessages.Model_BookTitleLengthPolicy,
                        policies.TitleLength.Minimum,
                        policies.TitleLength.Maximum)));
            }

            if (Summary == null
                || Summary.Length < policies.SummaryLength.Minimum
                || Summary.Length > policies.SummaryLength.Maximum)
            {
                messages.Add(new ValidationMessage(TypesCodes.Model_BookSummaryLengthPolicy,
                    string.Format(TypesMessages.Model_BookSummaryLengthPolicy,
                        policies.SummaryLength.Minimum,
                        policies.SummaryLength.Maximum)));
            }


            // Tags
            if (Tags == null
                || Tags.Length < policies.Tags.Count.Minimum
                || Tags.Length > policies.Tags.Count.Maximum)
            {
                messages.Add(new ValidationMessage(TypesCodes.Model_BookTagCountPolicy,
                    string.Format(TypesMessages.Model_BookTagCountPolicy,
                        policies.Tags.Count.Minimum,
                        policies.Tags.Count.Maximum)));
            }
            else if (Tags.Any(tag => tag.Length < policies.Tags.Length.Minimum || tag.Length > policies.Tags.Length.Maximum))
            {
                messages.Add(new ValidationMessage(TypesCodes.Model_BookTagLengthPolicy,
                    string.Format(TypesMessages.Model_BookTagLengthPolicy,
                        policies.Tags.Length.Minimum,
                        policies.Tags.Length.Maximum)));
            }

            ValidSections(messages, policies);

            return [.. messages];
        }

        /// <summary>
        /// Ensure that the first and last sections contain only one chapter, as they are designated  
        /// for the introduction and the conclusion. Also check that the section's title is valid.
        /// </summary>
        private void ValidSections(List<ValidationMessage> messages, ModelPoliciesBookSettings policies)
        {
            if (Sections == null
                || Sections.Count < policies.Sections.Count.Minimum + INTRO_AND_CONCLUSION_COUNT
                || Sections.Count > policies.Sections.Count.Maximum + INTRO_AND_CONCLUSION_COUNT)
            {
                messages.Add(new ValidationMessage(TypesCodes.Model_BookSectionCountPolicy,
                    string.Format(TypesMessages.Model_BookSectionCountPolicy,
                        policies.Sections.Count.Minimum,
                        policies.Sections.Count.Maximum)));
                return;
            }

            for (int sectionIndex = 0; sectionIndex < Sections.Count; sectionIndex++)
            {
                if (string.IsNullOrWhiteSpace(Sections[sectionIndex].Title)
                    || Sections[sectionIndex].Title.Length < policies.Sections.TitleLength.Minimum
                    || Sections[sectionIndex].Title.Length > policies.Sections.TitleLength.Maximum)
                {
                    messages.Add(new ValidationMessage(TypesCodes.Model_BookSectionTitleLength,
                        string.Format(TypesMessages.Model_BookSectionTitleLength, sectionIndex,
                            policies.Sections.TitleLength.Minimum,
                            policies.Sections.TitleLength.Maximum)));
                }

                if (sectionIndex == 0 || sectionIndex == Sections.Count - 1)
                {
                    if (Sections[sectionIndex].Chapters == null || Sections[sectionIndex].Chapters.Count != 1)
                        messages.Add(new ValidationMessage(
                            TypesCodes.Model_BookIntroConclusionPolicy, TypesMessages.Model_BookIntroConclusionPolicy));

                    continue;
                }

                ValidChapters(messages, sectionIndex, policies);
            }
        }


        /// <summary>
        /// Check that the minimum number of chapters is respected and that the section's title is valid.
        /// </summary>
        private void ValidChapters(List<ValidationMessage> messages, int sectionIndex, ModelPoliciesBookSettings policies)
        {
            if (Sections[sectionIndex].Chapters == null
                || Sections[sectionIndex].Chapters.Count < policies.Chapters.Count.Minimum
                || Sections[sectionIndex].Chapters.Count > policies.Chapters.Count.Maximum)
            {
                messages.Add(new ValidationMessage(TypesCodes.Model_BookChapterCountPolicy,
                    string.Format(TypesMessages.Model_BookChapterCountPolicy, Sections[sectionIndex].Index,
                        policies.Chapters.Count.Minimum,
                        policies.Chapters.Count.Maximum)));
                return;
            }

            for (int chapterIndex = 0; chapterIndex < Sections[sectionIndex].Chapters.Count; chapterIndex++)
            {
                var chapter = Sections[sectionIndex].Chapters[chapterIndex];

                if (string.IsNullOrWhiteSpace(chapter.Title)
                    || chapter.Title.Length < policies.Chapters.TitleLength.Minimum
                    || chapter.Title.Length > policies.Chapters.TitleLength.Maximum)
                {
                    messages.Add(new ValidationMessage(TypesCodes.Model_BookChapterTitlePolicy,
                        string.Format(TypesMessages.Model_BookChapterTitlePolicy,
                        Sections[sectionIndex].Index, chapter.Index,
                            policies.Chapters.TitleLength.Minimum,
                            policies.Chapters.TitleLength.Maximum)));
                }

                if (string.IsNullOrWhiteSpace(chapter.Content)
                    || chapter.Content!.Length < policies.Chapters.ContentLength.Minimum
                    || chapter.Content!.Length > policies.Chapters.ContentLength.Maximum)
                {
                    messages.Add(new ValidationMessage(TypesCodes.Model_BookChapterContentPolicy,
                        string.Format(TypesMessages.Model_BookChapterContentPolicy,
                        Sections[sectionIndex].Index, chapter.Index,
                            policies.Chapters.ContentLength.Minimum,
                            policies.Chapters.ContentLength.Maximum)));
                }

                ValidRelatedContents(messages, sectionIndex, chapter, policies);
            }
        }


        /// <summary>
        /// Validates that the policies related to the chapter's contents are respected.
        /// </summary>
        private void ValidRelatedContents(List<ValidationMessage> messages,
            int sectionIndex, Chapter chapter, ModelPoliciesBookSettings policies)
        {
            if (chapter.RelatedContents == null)
                chapter.RelatedContents = [];

            int cmin = policies.Synopsys.Length.Minimum;
            int cmax = policies.Synopsys.Length.Maximum;

            if (chapter.RelatedContents.Count < cmin || chapter.RelatedContents.Count > cmax)
            {
                messages.Add(new ValidationMessage(TypesCodes.Model_BookRelatedCountContentPolicy,
                    string.Format(TypesMessages.Model_BookRelatedContentCountPolicy,
                    Sections[sectionIndex].Index, chapter.Index, cmin, cmax)));
            }

            for (int relatedIndex = 0; relatedIndex < chapter.RelatedContents.Count; relatedIndex++)
            {
                int tmin = policies.Synopsys.Length.Minimum;
                int tmax = policies.Synopsys.Length.Maximum;

                if (chapter.RelatedContents[relatedIndex].Length < tmin || chapter.RelatedContents[relatedIndex].Length > tmax)
                {
                    messages.Add(new ValidationMessage(TypesCodes.Model_BookRelatedContentLengthPolicy,
                        string.Format(TypesMessages.Model_BookRelatedContentLengthPolicy,
                        Sections[sectionIndex].Index, chapter.Index, tmin, tmax)));
                    break;
                }
            }
        }
    }


    [DebuggerDisplay("{Title}, Chapters={Chapters.Count}")]
    public class Section
    {
        public Section() { }

        public Section(string title, int index)
        {
            Title = title;
            Index = index;
        }

        [ComparingIgnore]
        public int Index { get; set; }

        [ComparingDisplayName(nameof(ComparingDisplay.Title), typeof(ComparingDisplay))]
        public string Title { get; set; }

        [ComparingDisplayName(nameof(ComparingDisplay.Chapters), typeof(ComparingDisplay))]
        public List<Chapter> Chapters { get; set; } = [];

        [ComparingIgnore]
        public StorageUri? AudioUri { get; set; }

        [ComparingDisplayName(nameof(ComparingDisplay.Quiz), typeof(ComparingDisplay))]
        public Quiz? Quiz { get; set; }

        [ComparingIgnore]
        public string TaskId
        {
            get
            {
                return $"SEC{Index.ToString().PadLeft(3, '0')}";
            }
        }
    }

    [DebuggerDisplay("{Title}, Content={Usage.Total.TotalTokens}, Optimization={Usage.Total.ContentOptimization}")]
    public class Chapter
    {
        public Chapter() { }

        public Chapter(string title, int index)
        {
            Title = title;
            Index = index;
        }

        [ComparingIgnore]
        public int Index { get; set; }

        [ComparingDisplayName(nameof(ComparingDisplay.Title), typeof(ComparingDisplay))]
        public string Title { get; set; }

        [ComparingDisplayName(nameof(ComparingDisplay.Content), typeof(ComparingDisplay))]
        public string? Content { get; set; }

        [ComparingDisplayName(nameof(ComparingDisplay.RelatedContents), typeof(ComparingDisplay))]
        public List<string> RelatedContents { get; set; } = [];

        [ComparingDisplayName(nameof(ComparingDisplay.Image), typeof(ComparingDisplay))]
        public StorageUri? ImageUri { get; set; }

        [ComparingDisplayName(nameof(ComparingDisplay.Summary), typeof(ComparingDisplay))]
        public string? Summary { get; set; }

        [ComparingIgnore]
        public ChapterUsage Usage { get; set; } = new();

        [ComparingIgnore]
        public TimeSpan ReadingTime { get; set; }

        [ComparingIgnore]
        public StorageUri? AudioUri { get; set; }

        [ComparingIgnore]
        public StorageUri[]? AudioChunkUris { get; set; }

        [ComparingIgnore]
        public StorageUri? AudioSynchronizationUri { get; set; }

        [ComparingIgnore]
        public string TaskId
        {
            get
            {
                return $"CHP{Index.ToString().PadLeft(3, '0')}";
            }
        }

        /// <summary>
        /// External documentary references related to the content of the chapter.
        /// </summary>
        [ComparingDisplayName(nameof(ComparingDisplay.ExternalReferences), typeof(ComparingDisplay))]
        public ExternalSourceReference[]? ExternalReferences { get; set; }
    }

    [DebuggerDisplay("Total={Total.TotalTokens}, Prompt={Total.PromptTokens}, Completion={Total.CompletionTokens}")]
    public class ChapterUsage
    {
        public IncomeUsage Title { get; set; } = new();
        public IncomeUsage Resume { get; set; } = new();
        public IncomeUsage Content { get; set; } = new();
        public IncomeUsage RewriteConclusion { get; set; } = new();
        public IncomeUsage ContentOptimization { get; set; } = new();
        public IncomeUsage ContentSpellingCheck { get; set; } = new();
        public IncomeUsage Image { get; set; } = new();

        public IncomeUsage Total
        {
            get
            {
                return Title + Resume + Content + Image + ContentOptimization +
                    RewriteConclusion + ContentSpellingCheck;
            }
        }
    }

    [DebuggerDisplay("Questions={Questions.Count}")]
    public class Quiz
    {
        [JsonPropertyName("questions")]
        [ComparingDisplayName(nameof(ComparingDisplay.Questions), typeof(ComparingDisplay))]
        public List<QuizQuestion> Questions { get; set; } = [];
    }

    [DebuggerDisplay("{Text}")]

    public class QuizQuestion
    {
        [JsonPropertyName("text")]
        [ComparingDisplayName(nameof(ComparingDisplay.QuestionText), typeof(ComparingDisplay))]
        public required string Text { get; set; }

        [JsonPropertyName("answers")]
        [ComparingDisplayName(nameof(ComparingDisplay.QuestionAnswers), typeof(ComparingDisplay))]
        public List<QuizAnswer> Answers { get; set; } = [];

    }

    [DebuggerDisplay("{IsRight} - {Text}")]
    public class QuizAnswer
    {
        [JsonPropertyName("text")]
        [ComparingDisplayName(nameof(ComparingDisplay.AnswerText), typeof(ComparingDisplay))]
        public required string Text { get; set; }

        [JsonPropertyName("isRight")]
        [ComparingDisplayName(nameof(ComparingDisplay.AnswerIsRight), typeof(ComparingDisplay))]
        public required bool IsRight { get; set; }
    }
}
