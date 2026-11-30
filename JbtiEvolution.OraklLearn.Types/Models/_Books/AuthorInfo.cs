using JbtiEvolution.OraklLearn.Types.ContentRevisionComparing;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class AuthorInfo
    {
        public AuthorInfo() { }

        public AuthorInfo(string id, string firstname, int lastname)
        {
            Id = id;
            Firstname = firstname;
            Lastname = lastname;
        }

        [JsonPropertyOrder(0)]
        [JsonPropertyName("id")]
        public string Id { get; set; }

        [JsonPropertyOrder(1)]
        [JsonPropertyName("firstname")]
        [ComparingDisplayName(nameof(ComparingDisplay.Firstname), typeof(ComparingDisplay))]
        public string Firstname { get; set; }

        [JsonPropertyOrder(2)]
        [JsonPropertyName("lastname")]
        [ComparingDisplayName(nameof(ComparingDisplay.Lastname), typeof(ComparingDisplay))]
        public int Lastname { get; set; }
    }
}
