using Swashbuckle.AspNetCore.Annotations;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class ScoreSettings
    {
        private readonly int[] WeightingRange = [1, 5];
        private const string description1 = "The weighting points for a correctly answered question '";
        private const string description2 = "'. Accepted values are [1:5].";

        [SwaggerSchema(description1 + "multi choices" + description2)]
        [JsonPropertyName("choicesWeighting")]
        public int? ChoicesWeighting { get; set; }

        [SwaggerSchema(description1 + "scrambled" + description2)]
        [JsonPropertyName("scrambledWeighting")]
        public int? ScrambledWeighting { get; set; }

        [SwaggerSchema(description1 + "wordBox" + description2)]
        [JsonPropertyName("wordBoxWeighting")]
        public int? WordBoxWeighting { get; set; }

        [SwaggerSchema(description1 + "single select" + description2)]
        [JsonPropertyName("selectWeighting")]
        public int? SelectWeighting { get; set; }

        [SwaggerSchema(description1 + "yes/no choice" + description2)]
        [JsonPropertyName("yesNoWeighting")]
        public int? YesNoWeighting { get; set; }

        [SwaggerSchema(description1 + "free text" + description2)]
        [JsonPropertyName("textWeighting")]
        public int? TextWeighting { get; set; }

        [SwaggerSchema(description1 + "find the error" + description2)]
        [JsonPropertyName("findErrorWeighting")]
        public int? FindErrorWeighting { get; set; }

        [SwaggerSchema(description1 + "link words" + description2)]
        [JsonPropertyName("LineLinkWeighting")]
        public int? LineLinkWeighting { get; set; }

        [SwaggerSchema(description1 + "matrix matches" + description2)]
        [JsonPropertyName("matrixCategoryWeighting")]
        public int? MatrixCategoryWeighting { get; set; }

        [SwaggerSchema(description1 + "flow" + description2)]
        [JsonPropertyName("flowWeighting")]
        public int? FlowWeighting { get; set; }

        [SwaggerSchema(description1 + "find intruder" + description2)]
        [JsonPropertyName("intruderWeighting")]
        public int? IntruderWeighting { get; set; }

        [SwaggerSchema("The user interface calculates the production cost of the exam. This value " +
            "represents the chapter count used to calculate the cost. The value is presented to the user.")]
        [JsonPropertyName("presentedChapterCount")]
        [Range(1, 200)]
        public int PresentedChapterCount { get; set; }

        public virtual ValidationMessage[] Valid()
        {
            List<ValidationMessage> messages = [];

            // At least two types of questions must be defined
            int score = (ChoicesWeighting.HasValue ? 1 : 0)
                + (YesNoWeighting.HasValue ? 1 : 0)
                + (TextWeighting.HasValue ? 1 : 0)
                + (SelectWeighting.HasValue ? 1 : 0)
                + (WordBoxWeighting.HasValue ? 1 : 0)
                + (FindErrorWeighting.HasValue ? 1 : 0)
                + (LineLinkWeighting.HasValue ? 1 : 0)
                + (MatrixCategoryWeighting.HasValue ? 1 : 0)
                + (FlowWeighting.HasValue ? 1 : 0)
                + (ScrambledWeighting.HasValue ? 1 : 0)
                + (IntruderWeighting.HasValue ? 1 : 0);

            if (score < 2)
                messages.Add(new(TypesCodes.Model_AtLeastTwoQuestionKinds,
                      string.Format(TypesMessages.Model_AtLeastTwoQuestionKinds)));

            if (ChoicesWeighting.HasValue &&
                (ChoicesWeighting < WeightingRange[0] || WeightingRange[1] < ChoicesWeighting))
                messages.Add(new(TypesCodes.Model_RangeValueViolation,
                    string.Format(TypesMessages.Model_InvalidChoicesWeighting, WeightingRange[0], WeightingRange[1])));

            if (WordBoxWeighting.HasValue &&
                (WordBoxWeighting < WeightingRange[0] || WeightingRange[1] < WordBoxWeighting))
                messages.Add(new(TypesCodes.Model_RangeValueViolation,
                    string.Format(TypesMessages.Model_InvalidWordBoxWeighting, WeightingRange[0], WeightingRange[1])));

            if (YesNoWeighting.HasValue &&
                (YesNoWeighting < WeightingRange[0] || WeightingRange[1] < YesNoWeighting))
                messages.Add(new(TypesCodes.Model_RangeValueViolation,
                    string.Format(TypesMessages.Model_InvalidYesNoWeighting, WeightingRange[0], WeightingRange[1])));

            if (ScrambledWeighting.HasValue &&
                (ScrambledWeighting < WeightingRange[0] || WeightingRange[1] < ScrambledWeighting))
                messages.Add(new(TypesCodes.Model_RangeValueViolation,
                    string.Format(TypesMessages.Model_InvalidScrambledWeighting, WeightingRange[0], WeightingRange[1])));

            if (TextWeighting.HasValue &&
                (TextWeighting < WeightingRange[0] || WeightingRange[1] < TextWeighting))
                messages.Add(new(TypesCodes.Model_RangeValueViolation,
                    string.Format(TypesMessages.Model_InvalidTextWeighting, WeightingRange[0], WeightingRange[1])));

            if (FindErrorWeighting.HasValue &&
                (FindErrorWeighting < WeightingRange[0] || WeightingRange[1] < FindErrorWeighting))
                messages.Add(new(TypesCodes.Model_RangeValueViolation,
                    string.Format(TypesMessages.Model_InvalidFindErrorWeighting, WeightingRange[0], WeightingRange[1])));

            if (SelectWeighting.HasValue &&
                (SelectWeighting < WeightingRange[0] || WeightingRange[1] < SelectWeighting))
                messages.Add(new(TypesCodes.Model_RangeValueViolation,
                    string.Format(TypesMessages.Model_InvalidSelectWeighting, WeightingRange[0], WeightingRange[1])));

            if (FlowWeighting.HasValue &&
                (FlowWeighting < WeightingRange[0] || WeightingRange[1] < FlowWeighting))
                messages.Add(new(TypesCodes.Model_RangeValueViolation,
                    string.Format(TypesMessages.Model_InvalidFlowWeighting, WeightingRange[0], WeightingRange[1])));

            if (IntruderWeighting.HasValue &&
                (IntruderWeighting < WeightingRange[0] || WeightingRange[1] < IntruderWeighting))
                messages.Add(new(TypesCodes.Model_RangeValueViolation,
                    string.Format(TypesMessages.Model_InvalidIntruderWeighting, WeightingRange[0], WeightingRange[1])));

            if (LineLinkWeighting.HasValue &&
                (LineLinkWeighting < WeightingRange[0] || WeightingRange[1] < LineLinkWeighting))
                messages.Add(new(TypesCodes.Model_RangeValueViolation,
                    string.Format(TypesMessages.Model_InvalidLineLinkWeighting, WeightingRange[0], WeightingRange[1])));

            if (MatrixCategoryWeighting.HasValue &&
                (MatrixCategoryWeighting < WeightingRange[0] || WeightingRange[1] < MatrixCategoryWeighting))
                messages.Add(new(TypesCodes.Model_RangeValueViolation,
                    string.Format(TypesMessages.Model_InvalidMatrixCategoryWeighting, WeightingRange[0], WeightingRange[1])));

            return [.. messages];
        }
    }
}
