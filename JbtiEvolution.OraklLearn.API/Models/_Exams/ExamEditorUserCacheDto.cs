using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class ExamEditorUserCacheDto: ExamEditorRequest
    {
        /// <summary>
        /// Indicates whether the content requires AI review on the client side.
        /// </summary>
        [JsonPropertyName("toReview")]
        public bool ToReview { get; set; }

        /// <summary>
        /// Represents a pending transaction for AI content text review.
        /// </summary>
        [JsonPropertyName("reviewingTransactionId")]
        public Guid? ReviewingTransactionId { get; set; }
    }
}
