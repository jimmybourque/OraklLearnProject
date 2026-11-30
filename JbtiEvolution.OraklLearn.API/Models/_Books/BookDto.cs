using Swashbuckle.AspNetCore.Annotations;
using System.Diagnostics;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    [SwaggerSchema(Title = "Book", Description = "A book contains all the information defining a digital book, such as a summary, sections, chapters, text, external sources, images, and audio.")]
    [DebuggerDisplay("{Title}, Sections={Sections.Count}")]
    public class BookDto()
    {
        [SwaggerSchema("The unique ID of the book.")]
        [JsonPropertyName("bid")]
        public Guid Bid { get; set; }

        [SwaggerSchema("The language code of the book's content.")]
        [JsonPropertyName("language")]
        public string Language { get; set; }

        [SwaggerSchema("The date and time at which the book was generated.")]
        [JsonPropertyName("created")]
        public DateTime Created { get; set; }

        [SwaggerSchema("The book's title.")]
        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [SwaggerSchema("The URL of the book's cover image. The book image is an optional feature when generating the book.")]
        [JsonPropertyName("imageUrl")]
        public string? ImageUrl { get; set; }

        [SwaggerSchema("A short text that summarizes the content of the book.")]
        [JsonPropertyName("summary")]
        public string? Summary { get; set; }

        [SwaggerSchema("All book sections arranged in the correct sequence.")]
        [JsonPropertyName("sections")]
        public List<SectionDto>? Sections { get; set; } = [];

        [SwaggerSchema("A set of keyword tags representing the book.")]
        [JsonPropertyName("tags")]
        public List<string>? Tags { get; set; } = [];

        [SwaggerSchema("If available, the audiobook URL. Audio is an optional feature when generating the book.")]
        [JsonPropertyName("audioUrl")]
        public string? AudioUrl { get; set; }

        [SwaggerSchema("The estimated time a person would take to read the book. The value is based on an average reading time.")]
        [JsonPropertyName("readingTime")]
        public TimeSpan? ReadingTime { get; set; }
    }

    [SwaggerSchema(Title = "Section", Description = "A section of a book contains its chapters, associated images, audio, and external sources.")]
    [DebuggerDisplay("{Title}, Chapters={Chapters.Count}")]
    public class SectionDto
    {
        [SwaggerSchema("The sequential index value of the section.")]
        [JsonPropertyName("index")]
        public int Index { get; set; }

        [SwaggerSchema("The title of the section.")]
        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [SwaggerSchema("All chapters of the parent section arranged in the correct order.")]
        public List<ChapterDto>? Chapters { get; set; } = [];

        [SwaggerSchema("The quiz containing questions related to the chapters of the parent section.")]
        [JsonPropertyName("quiz")]
        public QuizDto? Quiz { get; set; }
    }

    [SwaggerSchema(Title = "Chapter", Description = "A chapter is a part of a section and contains a specific scope of information. It has been generated according to the specifications defined in the Related-Information of the book structure.")]
    [DebuggerDisplay("{Title}")]
    public class ChapterDto
    {
        [SwaggerSchema("The sequential index value of the chapter.")]
        [JsonPropertyName("index")]
        public int Index { get; set; }

        [SwaggerSchema("The title of the chapter.")]
        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [SwaggerSchema("The HTML-formatted text of the chapter's content.")]
        [JsonPropertyName("content")]
        public string? Content { get; set; }

        [SwaggerSchema("If available, the chapter image URL. " +
            "The chapter image is an optional feature when generating the book.")]
        [JsonPropertyName("imageUrl")]
        public string? ImageUrl { get; set; }

        [SwaggerSchema("The estimated time a person would take to read the chapter. The value is based on an average reading time.")]
        [JsonPropertyName("readingTime")]
        public TimeSpan? ReadingTime { get; set; }

        [SwaggerSchema("If available, the chapter audio URL. Audio is an optional feature when generating the book.")]
        [JsonPropertyName("audioUrl")]
        public string? AudioUrl { get; set; }

        [SwaggerSchema("If available, the URL of the word-timing sidecar associated with the chapter audio.")]
        [JsonPropertyName("audioSynchronizationUrl")]
        public string? AudioSynchronizationUrl { get; set; }

        [SwaggerSchema("A list of external sources relevant to the chapter's content.")]
        [JsonPropertyName("externalReferences")]
        public ExternalSourceReferenceDto[]? ExternalReferences { get; set; }
    }

    [SwaggerSchema(Title = "Quiz", Description = "At the end of the section, a quiz is provided to assess the reader's understanding of the information presented.")]
    [DebuggerDisplay("Questions={Questions.Count}")]
    public class QuizDto
    {
        [SwaggerSchema("The list of review questions to revise the knowledge of all chapters included in the section.")]
        [JsonPropertyName("questions")]
        public List<QuizQuestionDto>? Questions { get; set; } = [];
    }

    [SwaggerSchema(Title = "QuizQuestion", Description = "A question is used to assess the reader's understanding of the information documented in the section.")]
    [DebuggerDisplay("{Text}")]

    public class QuizQuestionDto
    {
        [SwaggerSchema("The content of the question.")]
        [JsonPropertyName("text")]
        public required string Text { get; set; }

        [SwaggerSchema("The possible answer choices for the question.")]
        [JsonPropertyName("answers")]
        public List<QuizAnswerDto>? Answers { get; set; } = [];
    }

    [SwaggerSchema(Title = "QuizAnswer")]
    [DebuggerDisplay("{IsRight} - {Text}")]
    public class QuizAnswerDto
    {
        [SwaggerSchema("The text of the answer.")]
        [JsonPropertyName("text")]
        public string? Text { get; set; }

        [SwaggerSchema("Indicates whether the answer is correct. Only one answer can be right.")]
        [JsonPropertyName("isRight")]
        public bool IsRight { get; set; }
    }

    [SwaggerSchema(Title = "ExternalSource", Description = "An external source does not necessarily originate the information but serves as a reference that documents similar content.")]
    [DebuggerDisplay("{Title} - {ParutionDate}")]
    public class ExternalSourceReferenceDto
    {
        [SwaggerSchema("The title of the source, which can be a book, a website, a file, or any other type of resource.")]
        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [SwaggerSchema("The publication date or year, if available.")]
        [JsonPropertyName("parutiondate")]
        public string? ParutionDate { get; set; }

        [SwaggerSchema("The names of the author(s), if present.")]
        [JsonPropertyName("author")]
        public List<string>? Authors { get; set; } = [];

        [SwaggerSchema("The name of the publisher associated with the source, if available.")]
        [JsonPropertyName("publisher")]
        public string? Publisher { get; set; }

        [SwaggerSchema("The type of source, such as a book, a website, or any other resource, if available.")]
        [JsonPropertyName("kind")]
        public string? Kind { get; set; }

        [SwaggerSchema("The name of the provider, if present.")]
        [JsonPropertyName("provider")]
        public string? Provider { get; set; }
    }
}
