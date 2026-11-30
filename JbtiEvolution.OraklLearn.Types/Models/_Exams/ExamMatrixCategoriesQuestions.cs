using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class ExamMatrixCategoriesQuestions
    {
        [JsonPropertyName("rootCategories")]
        public string[]? RootCategories { get; set; }

        [JsonPropertyName("vectors")]
        public ExamMatrixCategoriesVector[]? Vectors { get; set; }
    }

    public class ExamMatrixCategoriesVector
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("categories")]
        public string[]? Categories { get; set; }

        [JsonPropertyName("explanation")]
        public string? Explanation { get; set; }
    }
}
