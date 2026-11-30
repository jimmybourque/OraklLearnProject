using Swashbuckle.AspNetCore.Annotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Configuring
{
    public class ModelPoliciesBookSettings
    {
        [SwaggerSchema("Data policy for the book title.")]
        [JsonPropertyName("titleLength")]
        public ModelRangeSetting TitleLength { get; set; }

        [SwaggerSchema("Data policy for the summary of the book.")]
        [JsonPropertyName("summaryLength")]
        public ModelRangeSetting SummaryLength { get; set; }

        [SwaggerSchema("Data policy for book tags (keywords of the book).")]
        [JsonPropertyName("tags")]
        public BookModelTagSettings Tags { get; set; }

        [SwaggerSchema("Data policy for each section of the book.")]
        [JsonPropertyName("sections")]
        public BookModelSectionSettings Sections { get; set; }

        [SwaggerSchema("Data policy for section quizzes.")]
        [JsonPropertyName("quizzes")]
        public BookModelQuizSettings Quizzes { get; set; }

        [SwaggerSchema("Data policy for each chapter of the book.")]
        [JsonPropertyName("chapters")]
        public BookModelChapterSettings Chapters { get; set; }

        [SwaggerSchema("Provides the data policy for each subject, as included in the chapter synopsis of the book.")]
        [JsonPropertyName("synopsys")]
        public BookModelSynopsisSettings Synopsys { get; set; }

        [SwaggerSchema("Provides the data policy for each external references.")]
        [JsonPropertyName("externalReferences")]
        public BookModelExternalReferences ExternalReferences { get; set; }
    }

    [SwaggerSchema("Data policy for book tags (keywords of the book).")]
    public class BookModelSynopsisSettings
    {
        [SwaggerSchema("Specifies the minimum and maximum allowed length for a subject's text.")]
        [JsonPropertyName("length")]
        public ModelRangeSetting Length { get; set; }

        [SwaggerSchema("Specifies the minimum and maximum number of subjects allowed in the array.")]
        [JsonPropertyName("count")]
        public ModelRangeSetting Count { get; set; }
    }


    [SwaggerSchema("Data policy for section quizzes.")]
    public class BookModelQuizSettings
    {
        [SwaggerSchema("Specifies the minimum and maximum number of questions permitted in a quiz.")]
        [JsonPropertyName("questionCount")]
        public ModelRangeSetting QuestionCount { get; set; }

        [SwaggerSchema("Defines the minimum and maximum allowable length for question text.")]
        [JsonPropertyName("questionLength")]
        public ModelRangeSetting QuestionLength { get; set; }

        [SwaggerSchema("Specifies the minimum and maximum number of questions' answers permitted in a quiz.")]
        [JsonPropertyName("answerCount")]
        public ModelRangeSetting AnswerCount { get; set; }

        [SwaggerSchema("Defines the minimum and maximum allowable length for answer text.")]
        [JsonPropertyName("answerLength")]
        public ModelRangeSetting AnswerLength { get; set; }
    }

    [SwaggerSchema("Data policy for book tags (keywords of the book).")]
    public class BookModelTagSettings
    {
        [SwaggerSchema("Specifies the minimum and maximum allowed length for a tag's text.")]
        [JsonPropertyName("length")]
        public ModelRangeSetting Length { get; set; }

        [SwaggerSchema("Specifies the minimum and maximum number of tags allowed in the array.")]
        [JsonPropertyName("count")]
        public ModelRangeSetting Count { get; set; }
    }

    [SwaggerSchema("Data policy for each section of the book.")]
    public class BookModelSectionSettings
    {
        [SwaggerSchema("Specifies the minimum and maximum allowed length for a section title.")]
        [JsonPropertyName("titleLength")]
        public ModelRangeSetting TitleLength { get; set; }

        [SwaggerSchema("Specifies the minimum and maximum number of sections allowed in a book.")]
        [JsonPropertyName("count")]
        public ModelRangeSetting Count { get; set; }
    }

    [SwaggerSchema("Data policy for each chapter of the book.")]
    public class BookModelChapterSettings
    {
        [SwaggerSchema("Specifies the minimum and maximum allowed length for a chapter title.")]
        [JsonPropertyName("titleLength")]
        public ModelRangeSetting TitleLength { get; set; }

        [SwaggerSchema("Specifies the minimum and maximum number of chapters allowed in a section.")]
        [JsonPropertyName("count")]
        public ModelRangeSetting Count { get; set; }

        [SwaggerSchema("Specifies the minimum and maximum allowed length for a chapter's content.")]
        [JsonPropertyName("contentLength")]
        public ModelRangeSetting ContentLength { get; set; }
    }

    [SwaggerSchema("Defines the policy for a data value, its length, or the number of values within an array of objects.")]
    public class ModelRangeSetting
    {
        [SwaggerSchema("Specifies the minimum allowed value, data length, or number of objects.")]
        [JsonPropertyName("minimum")]
        public int Minimum { get; set; }

        [SwaggerSchema("Specifies the maximum allowed value, data length, or number of objects.")]
        [JsonPropertyName("maximum")]
        public int Maximum { get; set; }
    }

    [SwaggerSchema("Data policy for external references of the book.")]
    public class BookModelExternalReferences
    {
        [SwaggerSchema("Specifies the minimum and maximum allowed length for a reference title.")]
        [JsonPropertyName("titleLength")]
        public ModelRangeSetting TitleLength { get; set; }

        [SwaggerSchema("Specifies the minimum and maximum allowed length for a reference parution data.")]
        [JsonPropertyName("parutionDateLength")]
        public ModelRangeSetting ParutionDateLength { get; set; }

        [SwaggerSchema("Specifies the minimum and maximum allowed length for a reference author's name.")]
        [JsonPropertyName("authorLength")]
        public ModelRangeSetting AuthorLength { get; set; }

        [SwaggerSchema("Specifies the minimum and maximum allowed author's count.")]
        [JsonPropertyName("authorCount")]
        public ModelRangeSetting AuthorCount { get; set; }

        [SwaggerSchema("Specifies the minimum and maximum allowed length for a publisher title.")]
        [JsonPropertyName("publisherLength")]
        public ModelRangeSetting PublisherLength { get; set; }
    }
}
