using JbtiEvolution.OraklLearn.Types.Configuring;
using Swashbuckle.AspNetCore.Annotations;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class ExamSettings : ScoreSettings
    {
        private readonly int[] QuestionsValues = [10, 25, 45, 60, 75, 90, 110, 125];
        public const string QuestionsValuesString = "10, 25, 45, 60, 75, 90, 110, 125";

        private readonly int[] CountdownValues = [1, 15, 30, 45, 60, 80, 90, 100, 120, 150];
        public const string CountdownValuesString = "1, 15, 30, 45, 60, 80, 90, 100, 120, 150";

        private readonly string[] CountdownOptionValues = ["optional", "mandatory", "none"];
        public const string CountdownOptionValuesString = "optional, mandatory, none";

        [SwaggerSchema("The language used to generate the exam content. Accepted values are 'en' and 'fr'")]
        [JsonPropertyName("language")]
        [Length(2, 2)]
        public required string Language { get; set; }

        [SwaggerSchema("The unique ID (GUID) to reference a book.")]
        [JsonPropertyName("bid")]
        public Guid Bid { get; set; }

        [SwaggerSchema($"The expected number of questions that will be included in the exam. Acccepted values are {QuestionsValuesString}.")]
        [JsonPropertyName("questions")]
        public int Questions { get; set; }

        [SwaggerSchema("The user interface calculates the production cost of the exam. This value represents " +
            "the total cost presented to the user.")]
        [JsonPropertyName("presentedCost")]
        [Range(1, 200)]
        public decimal PresentedCost { get; set; }

        [SwaggerSchema($"The number of minutes allowed for the user to complete the exam. The countdown may " +
            $"be optional based on the CountdownOption value. Accepted values are {CountdownValuesString}.")]
        [JsonPropertyName("countdown")]
        public int? Countdown { get; set; }

        [SwaggerSchema($"Specify whether the user must have a time limit to answer the questions, if it is " +
            $"optional, or if there will be no mandatory countdown. Accepted values are {CountdownOptionValuesString}.")]
        [JsonPropertyName("countdownOption")]
        [MaxLength(20)]
        public string? CountdownOption { get; set; }

        public CountdownOptions GetOption() => CountdownOption switch
        {
            "mandatory" => CountdownOptions.Mandatory,
            "optional" => CountdownOptions.Optional,
            _ => CountdownOptions.None,
        };

        public ValidationMessage[] Valid(bool ignoreQuestions = false)
        {
            List<ValidationMessage> messages = [.. base.Valid()];

            if (!IsValidLanguage(Language))
                messages.Add(new(TypesCodes.Model_UnsupportedLanguageCode, TypesMessages.Model_UnsupportedLanguageCode));

            if (Bid == Guid.Empty)
                messages.Add(new(TypesCodes.Model_MissingBid, TypesMessages.Model_MissingBid));

            if (!ignoreQuestions)
            {
                if (!QuestionsValues.Any(v => v.Equals(Questions)))
                    messages.Add(new(TypesCodes.Model_PermittedValueViolation,
                        string.Format(TypesMessages.Model_InvalidQuestionCount, string.Join(",", QuestionsValues))));
            }

            if (!CountdownValues.Any(v => v.Equals(Countdown)))
                messages.Add(new(TypesCodes.Model_PermittedValueViolation,
                    string.Format(TypesMessages.Model_InvalidCountdownCount, string.Join(",", CountdownValues))));

            if (!CountdownOptionValues.Any(v => v.Equals(CountdownOption)))
                messages.Add(new(TypesCodes.Model_PermittedValueViolation,
                    string.Format(TypesMessages.Model_InvalidCountdownOptionCount, string.Join(",", CountdownOptionValues))));

            return [.. messages];
        }

        public static bool IsValidLanguage(string language)
        {
            string[] LANGUAGES = ["fr", "en"];
            return LANGUAGES.Any(e => e.Equals(language?.ToLower()) == true);
        }

        public ExamScores GetScores(ExamSettingsScores defaults) => new()
        {
            Choices = ChoicesWeighting ?? defaults.Choices,
            Select = SelectWeighting ?? defaults.Select,
            Text = TextWeighting ?? defaults.Text,
            FindError = FindErrorWeighting ?? defaults.FindError,
            Flow = FlowWeighting ?? defaults.Flow,
            LineLink = LineLinkWeighting ?? defaults.LineLink,
            MatrixCategory = MatrixCategoryWeighting ?? defaults.MatrixCategory,
            WordBox = WordBoxWeighting ?? defaults.WordBox,
            YesNo = YesNoWeighting ?? defaults.YesNo,
            Scrambled = ScrambledWeighting ?? defaults.Scrambled,
            Intruder = IntruderWeighting ?? defaults.Intruder
        };
    }
}
