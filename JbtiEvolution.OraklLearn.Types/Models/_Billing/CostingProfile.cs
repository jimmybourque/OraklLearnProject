using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class CostingProfile
    {
        /// <summary>
        /// Converts a calculated price into the whole number of credits charged to the user.
        /// Every billable operation is subject to the configured minimum before rounding up.
        /// </summary>
        public int GetChargedCredits(decimal calculatedCost)
        {
            return decimal.ToInt32(decimal.Ceiling(decimal.Max(Minimum, calculatedCost)));
        }

        /// <summary>
        /// Indicates whether this profile can safely override the system costing profile.
        /// </summary>
        public bool HasValidValues()
        {
            decimal[] values = [
                Minimum, ImageBook, SectionText, SectionAudio, SectionQuiz,
                ChapterImage, ChapterTextBase, ChapterTextLevel, ChapterAudioBase, ChapterAudioLevel,
                ExamChapter, Exam25Questions, Finetune, BookStructure, DeepStructure
            ];

            return values.All(value => value is >= 0.01m and <= 50m);
        }

        [JsonPropertyName("minimum")]
        [Range(0.01, 50)]
        public decimal Minimum { get; set; }

        [JsonPropertyName("imageBook")]
        [Range(0.01, 50)]
        public decimal ImageBook { get; set; }

        [JsonPropertyName("sectionText")]
        [Range(0.01, 50)]
        public decimal SectionText { get; set; }

        [JsonPropertyName("sectionAudio")]
        [Range(0.01, 50)]
        public decimal SectionAudio { get; set; }

        [JsonPropertyName("sectionQuiz")]
        [Range(0.01, 50)]
        public decimal SectionQuiz { get; set; }

        [JsonPropertyName("chapterImage")]
        [Range(0.01, 50)]
        public decimal ChapterImage { get; set; }

        [JsonPropertyName("chapterTextBase")]
        [Range(0.01, 50)]
        public decimal ChapterTextBase { get; set; }

        [JsonPropertyName("chapterTextLevel")]
        [Range(0.01, 50)]
        public decimal ChapterTextLevel { get; set; }

        [JsonPropertyName("chapterAudioBase")]
        [Range(0.01, 50)]
        public decimal ChapterAudioBase { get; set; }

        [JsonPropertyName("chapterAudioLevel")]
        [Range(0.01, 50)]
        public decimal ChapterAudioLevel { get; set; }

        [JsonPropertyName("examChapter")]
        [Range(0.01, 50)]
        public decimal ExamChapter { get; set; }

        [JsonPropertyName("exam25Questions")]
        [Range(0.01, 50)]
        public decimal Exam25Questions { get; set; }

        [JsonPropertyName("finetune")]
        [Range(0.01, 50)]
        public decimal Finetune { get; set; }

        [JsonPropertyName("bookStructure")]
        [Range(0.01, 50)]
        public decimal BookStructure { get; set; }

        [JsonPropertyName("deepStructure")]
        [Range(0.01, 50)]
        public decimal DeepStructure { get; set; }
    }
}
