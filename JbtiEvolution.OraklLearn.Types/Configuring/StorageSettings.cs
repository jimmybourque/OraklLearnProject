namespace JbtiEvolution.OraklLearn.Types.Configuring
{
    public class StorageSettings
    {
        public string AccountName { get; set; }
        public string AccountKey { get; set; }
        public string ProfileContainer { get; set; }
        public string TracingContainer { get; set; }
        public string CatalogContainer { get; set; }
        public string WorkingBlobContainer { get; set; }
        public string RevisionProjectContainer { get; set; }
        public string ExamEditorCachingContainer { get; set; }
        public string BookEditorCachingContainer { get; set; }

        public override bool Equals(object? obj)
        {
            return obj is StorageSettings settings &&
                   CatalogContainer == settings.CatalogContainer;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(CatalogContainer);
        }
    }
}
