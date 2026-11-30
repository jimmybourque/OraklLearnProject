using JbtiEvolution.OraklLearn.Types.Models;
using Swashbuckle.AspNetCore.Annotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class ExamEditorResponse
    {
        [SwaggerSchema("Unique identifier for the exam.")]
        [JsonPropertyOrder(0)]
        [JsonPropertyName("eid")]
        public Guid Eid { get; set; }

        [SwaggerSchema("Unique identifier for the book.")]
        [JsonPropertyOrder(1)]
        [JsonPropertyName("bid")]
        public Guid Bid { get; set; }

        [SwaggerSchema("The date and time when the exam was generated.")]
        [JsonPropertyName("date")]
        public DateTime? Date { get; set; }

        [SwaggerSchema("The title of the exam.")]
        [JsonPropertyOrder(2)]
        [JsonPropertyName("title")]
        public string Title { get; set; }

        [SwaggerSchema("The list of questions included in the exam.")]
        [JsonPropertyOrder(3)]
        [JsonPropertyName("questions")]
        public List<ExamQuestion> Questions { get; set; } = [];

        [SwaggerSchema("The definition of weighting points for each question type.")]
        [JsonPropertyOrder(6)]
        [JsonPropertyName("scores")]
        public ExamScores? Scores { get; set; }

        [SwaggerSchema("Specify whether the user must have a time limit to answer the questions, " +
            "if it is optional, or if there will be no mandatory countdown. Accepted values " +
            $"are {ExamSettings.CountdownOptionValuesString}.")]
        [JsonPropertyName("countdownOption")]
        public string? CountdownOption { get; set; }

        [SwaggerSchema("The number of minutes allowed for the user to complete the exam. " +
            "The countdown may be optional based on the CountdownOption value. " +
            $"Accepted values are {ExamSettings.CountdownValuesString}.")]
        [JsonPropertyName("countdownMinutes")]
        public int CountdownMinutes { get; set; }

        [SwaggerSchema("The user ID that owns the exam should be in email format.")]
        [JsonPropertyName("userId")]
        public string? UserId { get; set; }

        [SwaggerSchema("The exam version is 0 by default and is incremented each time it is saved.")]
        [JsonPropertyName("version")]
        public int Version { get; set; }

        [SwaggerSchema("The language of the content.")]
        [JsonPropertyName("language")]
        public string Language { get; set; }
    }
}
