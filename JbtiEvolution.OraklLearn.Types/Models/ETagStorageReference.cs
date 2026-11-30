using JbtiEvolution.OraklLearn.Types.Storing;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class ETagStorageReference : IStorageReference
    {
        public ETagStorageReference(string url, string? etag = null)
        {
            ArgumentNullException.ThrowIfNull(url);
            _id = url;
            ETag = etag;
        }

        private readonly string _id;
        public string Id => _id;
        public string? ETag { get; }
    }
}
