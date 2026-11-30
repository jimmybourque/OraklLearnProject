using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Instance.Core.Mutex
{
    public class MutexData(string name)
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = name;

        [JsonPropertyName("heartBeatUtcTime")]
        public DateTime HeartBeatUtcTime { get; set; }

        [JsonPropertyName("isLocked")]
        public bool IsLocked { get; set; }
    }
}
