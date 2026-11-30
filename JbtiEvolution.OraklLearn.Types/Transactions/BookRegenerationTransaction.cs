using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Models._Books;
using Swashbuckle.AspNetCore.Annotations;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Transactions
{
    public class BookRegenerationTransaction : TransactionBase
    {
        public const string SCHEMA = "BOOK-REGENERATOR-REQUEST-V1";

        public BookRegenerationTransaction()
        {
            Schema = SCHEMA;
            Version = 1;
        }

        [JsonPropertyOrder(21)]
        [SwaggerSchema("The language used to generate the content.")]
        [JsonPropertyName("language")]
        [Length(2, 2)]
        public string? Language { get; set; }

        [JsonPropertyOrder(22)]
        [JsonPropertyName("settings")]
        public BookRegenerationSettings? Settings { get; set; }

        [JsonPropertyOrder(23)]
        [SwaggerSchema("The user-defined book.")]
        [JsonPropertyName("userDefinedBook")]
        public Book? UserDefinedBook { get; set; }

        protected override string GetContextLanguage() => Language;

        public override string GetLabel() => TransactionMessages.BookRegeneratorLabel;
    }


    [DebuggerDisplay("{Bid} - {Title}")]
    public class UserDefinedBook
    {
        [JsonPropertyName("bid")]
        public Guid Bid { get; set; }

        [JsonPropertyName("language")]
        public string Language { get; set; }

        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("imageUri")]
        public StorageUri? ImageUri { get; set; }

        [JsonPropertyName("Summary")]
        public string? Summary { get; set; }

        [JsonPropertyName("sections")]
        public List<Section> Sections { get; set; } = [];

        [JsonPropertyName("tags")]
        public string[] Tags { get; set; } = [];

        [JsonPropertyName("version")]
        public int Version { get; set; }
    }


    [DebuggerDisplay("{Index} - {Title}, Chapters={Chapters.Count}")]
    public class BookEditingSection
    {
        [JsonPropertyName("index")]
        public int Index { get; set; }

        [JsonPropertyName("title")]
        public string Title { get; set; }

        [JsonPropertyName("chapters")]
        public List<BookEditingChapter> Chapters { get; set; } = [];
    }


    [DebuggerDisplay("{Index} - {Title}")]
    public class BookEditingChapter
    {
        [JsonPropertyName("index")]
        public int Index { get; set; }

        [JsonPropertyName("title")]
        public string Title { get; set; }

        [JsonPropertyName("content")]
        public string Content { get; set; }

        [JsonPropertyName("imageUri")]
        public StorageUri ImageUri { get; set; }

        [JsonPropertyName("summary")]
        public string Summary { get; set; }

        [JsonPropertyName("externalReferences")]
        public ExternalSourceReference[]? ExternalReferences { get; set; }
    }
}
