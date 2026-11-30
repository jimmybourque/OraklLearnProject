using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ContentRevisionReason
    {
        Save,
        BeforeRestore
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ContentRevisionChangeType
    {
        Added,
        Removed,
        Modified
    }

    public sealed class ContentRevisionSummary
    {
        [JsonPropertyName("version")]
        public int Version { get; set; }

        [JsonPropertyName("createdUtc")]
        public DateTimeOffset CreatedUtc { get; set; }

        [JsonPropertyName("userId")]
        public required string UserId { get; set; }

        [JsonPropertyName("title")]
        public required string Title { get; set; }

        [JsonPropertyName("reason")]
        public ContentRevisionReason Reason { get; set; }

        [JsonPropertyName("restoredFromVersion")]
        public int? RestoredFromVersion { get; set; }

        [JsonPropertyName("wasPublished")]
        public bool WasPublished { get; set; }
    }

    public sealed class ContentRevisionEnvelope<T>
    {
        [JsonPropertyName("metadata")]
        public required ContentRevisionSummary Metadata { get; set; }

        [JsonPropertyName("content")]
        public required T Content { get; set; }
    }

    public sealed class ContentRevisionListResponse
    {
        [JsonPropertyName("currentVersion")]
        public int CurrentVersion { get; set; }

        [JsonPropertyName("items")]
        public IReadOnlyList<ContentRevisionSummary> Items { get; set; } = [];
    }

    public sealed class RestoreContentRevisionRequest
    {
        [JsonPropertyName("expectedVersion")]
        public int ExpectedVersion { get; set; }
    }

    public sealed class RestoreContentRevisionResponse
    {
        [JsonPropertyName("version")]
        public int Version { get; set; }

        [JsonPropertyName("restoredFromVersion")]
        public int RestoredFromVersion { get; set; }
    }

    public sealed class ContentRevisionConflictResponse
    {
        [JsonPropertyName("currentVersion")]
        public int CurrentVersion { get; set; }
    }

    public sealed class ContentRevisionDifference
    {
        [JsonPropertyName("path")]
        public required string Path { get; set; }

        [JsonPropertyName("change")]
        public ContentRevisionChangeType Change { get; set; }
    }

    public sealed class ContentRevisionComparison
    {
        [JsonPropertyName("fromVersion")]
        public int FromVersion { get; set; }

        [JsonPropertyName("toVersion")]
        public int ToVersion { get; set; }

        [JsonPropertyName("differences")]
        public IReadOnlyList<ContentRevisionDifference> Differences { get; set; } = [];
    }
}
