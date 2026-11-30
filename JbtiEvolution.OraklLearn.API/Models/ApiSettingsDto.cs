namespace JbtiEvolution.OraklLearn.API.Models
{
    public class ApiSettingsDto
    {
        public string LogoutRedirectUrl { get; set; }
        public string AdminPortalUrl { get; set; }
        public string[] PublicPages { get; set; }
        public string[] ProtectedPages { get; set; }

        public int BookContentSasMinutes { get; set; }

        public int BookCachingCopierMaxMinutes { get; set; }

        public int BookCachingCopierParallelism { get; set; }

        public int BookEditorUploadUrlSasMinutes { get; set; }
        public int ProfileEventHistory { get; set; }
    }
}
