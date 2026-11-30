namespace JbtiEvolution.OraklLearn.Types.Configuring
{
    public class OpenIdSettings
    {
        public string UserIdentityIdClaim { get; set; }
        public string UserDisplayNameClaim { get; set; }
        public string TenantIdClaim { get; set; }
        public string UserObjectIdClaim { get; set; }
        public string FirstNameClaim { get; set; }
        public string LastNameClaim { get; set; }

        public string[] PublicPages { get; set; }
        public string[] ProtectedPages { get; set; }
    }
}
