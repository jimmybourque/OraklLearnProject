using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class IndexingCommandContent
    {
        [Obsolete("Only used by the serializer", true)]
        public IndexingCommandContent() { }

        public IndexingCommandContent(string userId, Guid contentId, IndexingContentKind kind)
        {
            UserId = userId;
            ContentId = contentId;
            Kind = kind;

            Validate();
        }

        [JsonPropertyName("userId")]
        public string UserId { get; set; }

        /// <summary>
        /// Unique identifier associated with the Book or Exam
        /// </summary>
        [JsonPropertyName("contentId")]
        public Guid ContentId { get; set; }

        [JsonPropertyName("kind")]
        public IndexingContentKind Kind { get; set; }

        [JsonIgnore]

        public string ResolvedStorageId => Kind switch
        {
            IndexingContentKind.Book => $"{ContentId.ToString().ToLower()}.{ObjectExtensions.ReleasedMarkdown}",
            IndexingContentKind.Exam => $"{ContentId.ToString().ToLower()}.{ObjectExtensions.ExamJson}",
            _ => throw new NotSupportedException($"{nameof(IndexingContentKind)}.{Kind}"),
        };

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(UserId))
                throw new ArgumentNullException(nameof(UserId));

            if (Guid.Empty == ContentId)
                throw new ArgumentNullException(nameof(ContentId));

            if (Kind == IndexingContentKind.Unknown)
                throw new ArgumentNullException(nameof(Kind));
        }
    }
}