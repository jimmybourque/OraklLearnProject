namespace JbtiEvolution.OraklLearn.Types
{
    public static class ObjectExtensions
    {
        // Use properties instead of constants to force project rebuilding if the values are modified.
        public static string InitialMarkdown { get; private set; } = "initial-md.json";
        public static string ReleasedMarkdown { get; private set; } = "released-md.json";
        public static string ReleasedPdf { get; private set; } = "released.pdf";
        public static string ReleasedEpub { get; private set; } = "released.epub";
        public static string CachedJpeg { get; private set; } = "cached.jpeg";
        public static string ReleasedJpeg { get; private set; } = "released.jpeg";
        public static string ReleasedMp3 { get; private set; } = "released.mp3";

        public static string ExamJson { get; private set; } = "exam.json";

        public static string ProfileStorage_UserPrefix = "user";
        public static string ProfileStorage_StatistiquePrefix = "stat";
        public static string ProfileStorage_SystemPrefix = "system";
        public static string ProfileStorage_DefaultCostFile = "default-cost.json";
        
        public static string IndexerStorage_Reports = "reports";
        public static string IndexerStorage_RecycleBin = "archives";

        public static string MutexStorage_Container = "mutex";
        public const string Mutex_DataIntegrity = "data-integrity";

        public static string AudioWordTimestamp = "audio-sync.json";
    }
}
