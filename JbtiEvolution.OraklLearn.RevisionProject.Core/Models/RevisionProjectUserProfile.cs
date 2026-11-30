using JbtiEvolution.OraklLearn.Types.Models;
using System.Diagnostics;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.RevisionProject.Core.Models
{
    public class RevisionProjectUserProfile
    {
        [JsonPropertyName("isEnabled")]
        public bool IsEnabled { get; set; }

        [JsonPropertyName("events")]
        public List<UserProfileEvent> Events { get; set; } = [];

        [JsonPropertyName("userId")]
        public string UserId { get; set; }

        [JsonPropertyName("revisionProjects")]
        public List<RevisionProjectProfileItem> RevisionProjects { get; set; } = [];
    }


    [DebuggerDisplay("Id={Id}, Session={SessionEnabled}")]
    public class RevisionProjectProfileItem
    {
        [JsonPropertyName("id")]
        public Guid Id { get; set; }

        [JsonPropertyName("sessionEnabled")]
        public bool SessionEnabled { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; }

        [JsonPropertyName("exams")]
        public List<RevisionProjectProfileExamItem> Exams { get; set; } = [];
    }

    public class RevisionProjectProfileExamItem
    {
        [JsonPropertyName("title")]
        public string Title { get; set; }

        [JsonPropertyName("date")]
        public DateTime Date { get; set; }
    }
}
