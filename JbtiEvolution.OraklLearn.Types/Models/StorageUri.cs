using JbtiEvolution.OraklLearn.Types.ContentRevisionComparing;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class StorageUri
    {
        public StorageUri() { }

        public StorageUri(string uri, StorageScopes scope)
        {
            Uri = uri;
            Scopes = scope;
        }

        public string Uri { get; set; }

        [ComparingIgnore]
        public StorageScopes Scopes { get; set; }
    }

    public enum StorageScopes
    {
        Working = 0,
        Public = 1
    }
}
