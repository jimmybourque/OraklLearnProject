using JbtiEvolution.OraklLearn.Types.Models;
using Swashbuckle.AspNetCore.Annotations;
using System.Diagnostics;
using System.Runtime.Serialization;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class SpellingCheckMdRequest
    {
        [SwaggerSchema("The text to be used for any spelling issues.")]
        [JsonPropertyOrder(0)]
        [JsonPropertyName("text")]
        public required string Text { get; set; }
    }

    public class BookEditorDto
    {
        [SwaggerSchema("Keywords that highlight the book.")]
        [JsonPropertyOrder(0)]
        [JsonPropertyName("tags")]
        public string[] Tags { get; set; } = [];

        [SwaggerSchema("Unique identifier for the book.")]
        [JsonPropertyOrder(1)]
        [JsonPropertyName("bid")]
        public Guid Bid { get; set; }

        [SwaggerSchema("The date and time when the book was generated.")]
        [JsonPropertyOrder(2)]
        [JsonPropertyName("date")]
        public DateTime? Date { get; set; }

        [SwaggerSchema("The user ID that owns the exam should be in email format.")]
        [JsonPropertyOrder(4)]
        [JsonPropertyName("userId")]
        public string? UserId { get; set; }

        [SwaggerSchema("The language of the content.")]
        [JsonPropertyOrder(5)]
        [JsonPropertyName("language")]
        public string Language { get; set; }

        [SwaggerSchema("The title of the book.")]
        [JsonPropertyOrder(2)]
        [JsonPropertyName("title")]
        public string Title { get; set; }

        [SwaggerSchema("The book version is 0 by default and is incremented each time it is saved.")]
        [JsonPropertyOrder(3)]
        [JsonPropertyName("version")]
        public int Version { get; set; }

        [SwaggerSchema("A summary providing a quick description of the book.")]
        [JsonPropertyOrder(4)]
        public string? Summary { get; set; }

        [SwaggerSchema("URL referencing the cover book image")]
        [JsonPropertyName("imageUrl")]
        public string? ImageUrl { get; set; }

        [SwaggerSchema("Cache entry ID corresponding to the book cover image")]
        [JsonPropertyName("imageId")]
        public string? ImageId { get; set; }

        [SwaggerSchema("The structure of the book with each section and chapter parts.")]
        [JsonPropertyOrder(5)]
        [JsonPropertyName("sections")]
        public List<BookEditorSectionDto> Sections { get; set; } = [];

        [SwaggerSchema("The evaluation outcome of the KPI content.")]
        [JsonPropertyOrder(6)]
        [JsonPropertyName("kpiReport")]
        public BookEditorKpiReport? KpiReport { get; set; }
    }

    public class BookEditorKpiReport
    {
        [JsonPropertyName("kpi")]
        public BookEditorKpi Kpi { get; set; }
    }


    public class BookEditorKpi
    {
        [JsonPropertyName("measures")]
        public BookEditorKpiMeasure[] Measures { get; set; }
    }


    public class BookEditorKpiMeasure
    {
        [JsonPropertyName("catalog")]
        public string Catalog { get; set; }

        [JsonPropertyName("categoryId")]
        public int CategoryId { get; set; }

        [JsonPropertyName("categoryName")]
        public string CategoryName { get; set; }

        [JsonPropertyName("description")]
        public string Description { get; set; }

        [JsonPropertyName("recommendation")]
        public string Recommendation { get; set; }

        [JsonPropertyName("severity")]
        public string Severity { get; set; }

        [JsonPropertyName("examples")]
        public BookEditorKpiExample[] Examples { get; set; }
    }


    public class BookEditorKpiExample
    {
        [JsonPropertyName("index")]
        public int Index { get; set; }

        [JsonPropertyName("example")]
        public string Example { get; set; }

        [JsonPropertyName("recommendation")]
        public string Recommendation { get; set; }
    }


    [DebuggerDisplay("Index={Index}, Chapters={Chapters.Count}, Title={Title}")]
    public class BookEditorSectionDto
    {
        [SwaggerSchema("Unique identifier representing the version of the content. It allows detecting changes by comparing versions.")]
        [JsonPropertyName("etag")]
        public string ETag { get; set; }

        [SwaggerSchema("The sequential index value of the section.")]
        [JsonPropertyName("index")]
        public int Index { get; set; }

        [SwaggerSchema("The title of the section.")]
        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [SwaggerSchema("All chapters of the parent section arranged in the correct order.")]
        [JsonPropertyName("chapters")]
        public List<BookEditorChapterDto>? Chapters { get; set; } = [];

        [SwaggerSchema("At the end of the section, a quiz is provided to assess the reader's understanding of the information presented.")]
        [JsonPropertyName("quiz")]
        public QuizDto? Quiz { get; set; }
    }


    [DebuggerDisplay("Index={Index}, Title={Title}")]
    public class BookEditorChapterDto
    {
        [SwaggerSchema("Unique identifier representing the version of the content. It allows detecting changes by comparing versions.")]
        [JsonPropertyName("etag")]
        public string ETag { get; set; }

        [SwaggerSchema("The sequential index value of the chapter.")]
        [JsonPropertyName("index")]
        public int Index { get; set; }

        [SwaggerSchema("The title of the chapter.")]
        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [SwaggerSchema("The HTML-formatted text of the chapter's content.")]
        [JsonPropertyName("content")]
        public string? Content { get; set; }

        [SwaggerSchema("URL referencing the chapter image")]
        [JsonPropertyName("imageUrl")]
        public string? ImageUrl { get; set; }

        [SwaggerSchema("Cache entry ID corresponding to the chapter image")]
        [JsonPropertyName("imageId")]
        public string? ImageId { get; set; }

        [SwaggerSchema("External references to similar information.")]
        [JsonPropertyName("externalReferences")]
        public ExternalSourceReference[]? ExternalReferences { get; set; }

        [SwaggerSchema("The evaluation outcome of the KPI content.")]
        [JsonPropertyName("kpiReport")]
        public BookEditorKpiReport? KpiReport { get; set; }
    }

    public enum UploadImageContentTypes
    {
        Jpeg = 0
    }


    [DebuggerDisplay("ImageId={ImageId}")]
    public class UploadUrlResponse
    {
        [SwaggerSchema("API URL used to upload the image. The API validates the content type and maximum size before storing it.")]
        [JsonPropertyName("url")]
        public string Url { get; set; }

        [SwaggerSchema("ID that references the image in the user-cache.")]
        [JsonPropertyName("imageId")]
        public string ImageId { get; set; }
    }
}
