namespace JbtiEvolution.OraklLearn.Connectors.AzureBlob.Models
{
    public class BlobSettings(string accountName, string containerName, string accessKey)
    {
        public string ContainerName { get; } = containerName;
        public string AccountName { get; } = accountName;
        public string AccessKey { get; set; } = accessKey;
    }
}
