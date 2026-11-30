namespace JbtiEvolution.OraklLearn.Types.Configuring
{
    public sealed class ContainerStorageSettings(
        string accountName, string containerName, string accessKey)
    {
        public string AccountName { get; private set; } = accountName;
        public string ContainerName { get; private set; } = containerName;
        public string AccessKey { get; private set; } = accessKey;
    }
}
