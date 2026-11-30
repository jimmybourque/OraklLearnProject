using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class BookDeeperSettings : BookSettings
    {
        [JsonPropertyName("bid")]
        public Guid Bid { get; set; }

        [JsonPropertyName("fragment")]
        [MaxLength(50)] // Just to prevent large volumes in case of an attack, the rest is reviewed manually.
        public string Fragment { get; set; }

        public override ValidationMessage[] Valid()
        {
            List<ValidationMessage> messages = new(base.Valid());

            if (Bid == Guid.Empty)
                messages.Add(new(TypesCodes.Model_MissingBid, TypesMessages.Model_MissingBid));

            if (!Regex.IsMatch(Fragment, "^S\\d+(C\\d+)?$"))
                messages.Add(new(TypesCodes.Model_BadValueFragment, TypesMessages.Model_BadValueFragment));

            return messages.ToArray();
        }
    }
}
