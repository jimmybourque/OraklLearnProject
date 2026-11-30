using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class RegistryIndex
    {
        [JsonPropertyName("lastUpdate")]
        public DateTime LastUpdate { get; set; }

        [JsonPropertyName("entries")]
        public List<RegistryEntry> Entries { get; set; } = [];
    }

    public class RegistryEntry
    {
        [JsonPropertyName("profileId")]
        public string ProfileId { get; set; }

        [JsonPropertyName("contentId")]
        public Guid ContentId { get; set; }

        [JsonPropertyName("relationship")]
        public RegistryRelationship Relationship { get; set; }
    }
}