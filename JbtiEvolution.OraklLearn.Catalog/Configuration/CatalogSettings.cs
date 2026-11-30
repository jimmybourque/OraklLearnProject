namespace JbtiEvolution.OraklLearn.Catalog.Configuration
{
    public class CatalogSettings
    {
        public string BookIndexBlobName { get; set; }
        public string ExamIndexBlobName { get; set; }
        public int BucketLockingMaxDuration { get; set; }
        public int CacheSyncInterval { get; set; }
    }
}
