using System.Diagnostics;
using System.Text;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    [DebuggerDisplay("{Title} - {ParutionDate}")]
    public class ExternalSourceReference
    {
        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("parutiondate")]
        public string? ParutionDate { get; set; }

        [JsonPropertyName("author")]
        public List<string> Authors { get; set; } = [];

        [JsonPropertyName("publisher")]
        public string? Publisher { get; set; }

        [JsonPropertyName("kind")]
        public string? Kind { get; set; }

        [JsonPropertyName("provider")]
        public string? Provider { get; set; }

        public override string ToString()
        {
            StringBuilder sb = new(string.Join(", ", Authors));

            if (!string.IsNullOrEmpty(ParutionDate))
            {
                if (sb.Length == 0)
                    sb.Append(ParutionDate);
                else
                    sb.Append(" (" + ParutionDate + ")");
            }

            if (sb.Length == 0)
                sb.Append(Title);
            else
                sb.Append(", " + Title);

            if (!string.IsNullOrEmpty(Publisher))
                sb.Append(", " + Publisher);

            if (!string.IsNullOrEmpty(Kind))
                sb.Append(", " + Kind);

            if (!string.IsNullOrEmpty(Provider))
                sb.Append(", " + Provider);

            return sb.ToString();
        }
    }
}
