using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Models;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Transactions
{
    public class ContentWriterTransaction : TransactionBase
    {
        public const string SCHEMA = "CONTENT-WRITER-REQUEST-V1";

        [JsonPropertyName("book")]
        public Book? Book { get; set; }

        [JsonPropertyName("settings")]
        public ContentWriterSettings? Settings { get; set; }

        [JsonPropertyName("writtenTitle")]
        public string? WrittenTitle { get; set; }

        [JsonPropertyName("writtenContent")]
        public string? WrittenContent { get; set; }

        [JsonPropertyName("writtenTags")]
        public string[]? WrittenTags { get; set; }

        [JsonPropertyName("writtenExternalReferences")]
        public ExternalSourceReference[]? WrittenExternalReferences { get; set; }

        public ContentWriterTransaction()
        {
            Schema = SCHEMA;
            Version = 1;
        }

        public virtual ValidationMessage[] Valid(ModelPoliciesContentWriterRequest policy)
        {
            List<ValidationMessage> messages = [];

            if (Settings is null || Book is null)
            {
                messages.Add(new ValidationMessage(TypesCodes.ContentWriterMissingProperty, TypesMessages.ContentWriterMissingProperty));
                return [.. messages];
            }

            if (Settings.Scope == ContentWriterScope.Summary ||
                Settings.Scope == ContentWriterScope.Introduction ||
                Settings.Scope == ContentWriterScope.Conclusion)
            {
                // Number of [n1] chapters containing a content with at least [n2] caracters.
                int chapterCount = Book.Sections?
                    .Sum(section => section.Chapters?
                    .Where(chp => chp.Content?.Length >= policy.ContentLength.Minimum && chp.Content?.Length <= policy.ContentLength.Maximum)?
                    .Count() ?? 0) ?? 0;

                chapterCount = chapterCount - 2; /* excluding introduction and conclusion */

                if (chapterCount < policy.ChapterCount.Minimum || chapterCount > policy.ChapterCount.Maximum)
                    messages.Add(new ValidationMessage(TypesCodes.ContentWriterChapterNonChapterCountViolation,
                        string.Format(TypesMessages.ContentWriterChapterNonChapterCountViolation,
                            policy.ChapterCount.Minimum, policy.ChapterCount.Maximum, policy.ContentLength.Minimum)));

                if (Settings.SectionIndex.HasValue || Settings.ChapterIndex.HasValue)
                    messages.Add(new ValidationMessage(TypesCodes.ContentWriterNotAllowedChapterIndexes,
                        string.Format(TypesMessages.ContentWriterNotAllowedChapterIndexes, Settings.Scope)));

            }
            else if (Settings.Scope == ContentWriterScope.Chapter)
            {

                int chapterCount = Book.Sections?.Sum(section => section.Chapters?.Count ?? 0) ?? 0;
                chapterCount = chapterCount - 2; /* excluding introduction and conclusion */

                if (chapterCount < policy.ChapterCount.Minimum || chapterCount > policy.ChapterCount.Maximum)
                    messages.Add(new ValidationMessage(TypesCodes.ContentWriterChapterCountViolation,
                        string.Format(TypesMessages.ContentWriterChapterCountViolation,
                            policy.ChapterCount.Minimum, policy.ChapterCount.Maximum)));

                // The Section and Chapter indexes must be defined and valid
                if ((!Settings.SectionIndex.HasValue || Settings.SectionIndex.Value < 0) ||
                    (!Settings.ChapterIndex.HasValue || Settings.ChapterIndex.Value < 0) ||
                    Book.Sections == null ||
                    Settings.SectionIndex.Value >= Book.Sections.Count ||
                    Book.Sections[Settings.SectionIndex.Value].Chapters == null ||
                    Settings.ChapterIndex.Value >= Book.Sections[Settings.SectionIndex.Value].Chapters.Count)
                    messages.Add(new ValidationMessage(TypesCodes.ContentWriterInvalidChapterIndex, TypesMessages.ContentWriterInvalidChapterIndex));
                else if (Settings.WriteExternalReferences)
                {
                    var content = Book.Sections[Settings.SectionIndex.Value].Chapters[Settings.ChapterIndex.Value].Content;
                    content = content == null ? "" : content.Trim();

                    if (!Settings.WriteContent && content.Length < policy.ExtRefsMinContentLength)
                        messages.Add(new ValidationMessage(TypesCodes.ContentWriterMissingWriteContentOrText,
                          string.Format(TypesMessages.ContentWriterMissingWriteContentOrText, policy.ExtRefsMinContentLength)));
                }
            }

            messages.AddRange(Settings.Valid());

            return [.. messages];
        }

        protected override string GetContextLanguage() => Settings?.Language ?? GetContextCulture();

        public override string GetLabel() => TransactionMessages.ContentWriterLabel;
    }
}
