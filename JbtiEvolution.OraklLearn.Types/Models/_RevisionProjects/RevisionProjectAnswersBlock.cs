using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class RevisionProjectAnswersBlock
    {
        [JsonPropertyName("answers")]
        public List<ExamQuestion>? Answers { get; set; }

        [JsonPropertyName("noAnsweredIndex")]
        public List<int>? NoAnsweredIndex { get; set; }
    }
}
