using JbtiEvolution.OraklLearn.Types.Models;

namespace JbtiEvolution.OraklLearn.Connectors.AzureBlob.Models
{
    public class CopierBlobItem
    {
        public CopierBlobItem(string sourceId, string destinationId)
        {
            SourceId = !string.IsNullOrWhiteSpace(sourceId)
                ? sourceId
                : throw new ArgumentNullException(nameof(sourceId));

            DestinationId = !string.IsNullOrWhiteSpace(destinationId)
                ? destinationId
                : throw new ArgumentNullException(nameof(destinationId));
        }

        public string SourceId { get; }
        public string? DestinationId { get; }
        public Chapter? Chapter { get; set; }
    }
}
