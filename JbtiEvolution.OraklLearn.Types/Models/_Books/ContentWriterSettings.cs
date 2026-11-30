using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class ContentWriterSettings
    {
        [JsonPropertyName("language")]
        public string Language { get; set; }

        [JsonPropertyName("scope")]
        public ContentWriterScope Scope { get; set; }

        [JsonPropertyName("writeTitle")]
        public bool WriteTitle { get; set; }

        [JsonPropertyName("writeContent")]
        public bool WriteContent { get; set; }

        [JsonPropertyName("writeTags")]
        public bool WriteTags { get; set; }

        [JsonPropertyName("writeExternalReferences")]
        public bool WriteExternalReferences { get; set; }

        [JsonPropertyName("sectionIndex")]
        public int? SectionIndex { get; set; }

        [JsonPropertyName("chapterIndex")]
        public int? ChapterIndex { get; set; }


        public virtual ValidationMessage[] Valid()
        {
            List<ValidationMessage> messages = [];

            if (Scope == ContentWriterScope.Summary)
            {
                if (!WriteTitle && !WriteTags && !WriteContent)
                    messages.Add(new ValidationMessage(TypesCodes.Model_ContentWriterMissingOption1,
                        string.Format(TypesMessages.Model_ContentWriterMissingOption, $"{nameof(WriteTitle)}, {nameof(WriteTags)}, {nameof(WriteContent)}")));
            }
            else if (Scope == ContentWriterScope.Introduction || Scope == ContentWriterScope.Conclusion)
            {
                if (!WriteContent)
                    messages.Add(new ValidationMessage(TypesCodes.Model_ContentWriterMissingOption2,
                        string.Format(TypesMessages.Model_ContentWriterMissingOption, nameof(WriteContent))));
            }
            else if (Scope == ContentWriterScope.Chapter)
            {
                if (!WriteTitle && !WriteContent && !WriteExternalReferences)
                    messages.Add(new ValidationMessage(TypesCodes.Model_ContentWriterMissingOption3,
                        string.Format(TypesMessages.Model_ContentWriterMissingOption, $"{nameof(WriteTitle)}, {nameof(WriteContent)}, {nameof(WriteExternalReferences)}")));

                if (!SectionIndex.HasValue || !ChapterIndex.HasValue)
                    messages.Add(new ValidationMessage(TypesCodes.ModelSectionChapterIndexesRequired,
                        TypesMessages.ModelSectionChapterIndexesRequired));
            }
            else
                messages.Add(new ValidationMessage(TypesCodes.Model_ContentWriterInvalidScope,
                    string.Format(TypesMessages.Model_ContentWriterInvalidScope, Scope)));

            return [.. messages];
        }

        public override string ToString()
        {
            return $"{nameof(WriteTitle)}={WriteTitle}, {nameof(WriteContent)}={WriteContent}, {nameof(WriteTags)}={WriteTags}, {nameof(WriteExternalReferences)}={WriteExternalReferences}";
        }
    }
}
