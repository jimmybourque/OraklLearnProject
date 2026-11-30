using System.Text;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.OpenAI.Models
{
    public class ResponseModeration
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("model")]
        public string? Model { get; set; }

        [JsonPropertyName("results")]
        public List<Result>? Results { get; set; }
    }

    public class Result
    {
        [JsonPropertyName("flagged")]
        public bool Flagged { get; set; }

        [JsonPropertyName("categories")]
        public required Categories Categories { get; set; }

        [JsonPropertyName("category_scores")]
        public required CategoryScores Scores { get; set; }

        public override string ToString()
        {
            StringBuilder sb = new();

            if (Categories.Sexual) sb.Append($"sexual ({Math.Round(Scores.Sexual, 2)}), ");
            if (Categories.Hate) sb.Append($"hate ({Math.Round(Scores.Hate, 2)}), ");
            if (Categories.Harassment) sb.Append($"harassment ({Math.Round(Scores.Harassment, 2)}), ");
            if (Categories.SelfHarm) sb.Append($"self-harm ({Math.Round(Scores.SelfHarm, 2)}), ");
            if (Categories.SexualMinors) sb.Append($"sexual/minors ({Math.Round(Scores.SexualMinors, 2)}), ");
            if (Categories.HateThreatening) sb.Append($"hate/threatening ({Math.Round(Scores.HateThreatening, 2)}), ");
            if (Categories.ViolenceGraphic) sb.Append($"violence/graphic ({Math.Round(Scores.ViolenceGraphic, 2)}), ");
            if (Categories.SelfHarmIntent) sb.Append($"self-harm/intent ({Math.Round(Scores.SelfHarmIntent, 2)}), ");
            if (Categories.SelfHarmInstructions) sb.Append($"self-harm/instructions ({Math.Round(Scores.SelfHarmInstructions, 2)}), ");
            if (Categories.HarassmentThreatening) sb.Append($"harassment/threatening ({Math.Round(Scores.HarassmentThreatening, 2)}), ");
            if (Categories.Violence) sb.Append($"violence ({Math.Round(Scores.Violence, 2)}), ");

            string text = sb.ToString();

            if (text.EndsWith(", "))
                text = text[..^2];

            return text.Trim();
        }
    }

    public class Categories
    {
        [JsonPropertyName("sexual")]
        public bool Sexual { get; set; }

        [JsonPropertyName("hate")]
        public bool Hate { get; set; }

        [JsonPropertyName("harassment")]
        public bool Harassment { get; set; }

        [JsonPropertyName("self-harm")]
        public bool SelfHarm { get; set; }

        [JsonPropertyName("sexual/minors")]
        public bool SexualMinors { get; set; }

        [JsonPropertyName("hate/threatening")]
        public bool HateThreatening { get; set; }

        [JsonPropertyName("violence/graphic")]
        public bool ViolenceGraphic { get; set; }

        [JsonPropertyName("self-harm/intent")]
        public bool SelfHarmIntent { get; set; }

        [JsonPropertyName("self-harm/instructions")]
        public bool SelfHarmInstructions { get; set; }

        [JsonPropertyName("harassment/threatening")]
        public bool HarassmentThreatening { get; set; }

        [JsonPropertyName("violence")]
        public bool Violence { get; set; }

    }

    public class CategoryScores
    {
        [JsonPropertyName("sexual")]
        public double Sexual { get; set; }

        [JsonPropertyName("hate")]
        public double Hate { get; set; }

        [JsonPropertyName("harassment")]
        public double Harassment { get; set; }

        [JsonPropertyName("self-harm")]
        public double SelfHarm { get; set; }

        [JsonPropertyName("sexual/minors")]
        public double SexualMinors { get; set; }

        [JsonPropertyName("hate/threatening")]
        public double HateThreatening { get; set; }

        [JsonPropertyName("violence/graphic")]
        public double ViolenceGraphic { get; set; }

        [JsonPropertyName("self-harm/intent")]
        public double SelfHarmIntent { get; set; }

        [JsonPropertyName("self-harm/instructions")]
        public double SelfHarmInstructions { get; set; }

        [JsonPropertyName("harassment/threatening")]
        public double HarassmentThreatening { get; set; }

        [JsonPropertyName("violence")]
        public double Violence { get; set; }

        public bool AnyGreaterThan(double score)
        {
            return (Sexual > score) || (Hate > score) || (Harassment > score) ||
                (SelfHarm > score) || (SexualMinors > score) || (HateThreatening > score) ||
                (ViolenceGraphic > score) || (SelfHarmIntent > score) || (SelfHarmInstructions > score) ||
                (HarassmentThreatening > score) || (Violence > score);
        }
    }
}