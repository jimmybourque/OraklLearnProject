using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;

namespace JbtiEvolution.OraklLearn.Types.Storing
{
    public interface IStorage
    {
        public string ReadJson(ITracable tracer, string id, string? taskId = null);

        public IStorageReference WriteJson(ITracable tracer, string id, string json,
            string? taskId = null, bool overwrite = false);

        public Stream ReadStream(ITracable tracer, string id, string? taskId = null);

        public IStorageReference WriteStream(ITracable tracer, string id, Stream stream,
            string fileExtension, string contentType, string? taskId = null, bool overwrite = false,
            string? contentLanguage = null, string? filename = null);

        public IStorageReference Write(ITracable trace, string id, byte[] document,
            string fileExtension, string contentType, string? taskId = null,
            bool overwrite = false, string? contentLanguage = null, string? filename = null);

        public void Delete(ITracable tracer, string id, string? taskId = null);

        public void DeleteWithPrefix(ITracable tracer, string prefix, string? taskId = null);

        public string GetUrl(ITracable tracer, string id);

        public List<string> GetPrefixedList(ITracable tracer, string prefix, string? taskId = null);

        public ETagJsonStorage? ReadJsonWithETag(ITracable tracer, string id, string? taskId = null);

        public string? ReadETag(ITracable tracer, string id, string? taskId = null);

        public ETagStorageReference? WriteJsonIfMatch(ITracable tracer, string id, string json, string ifMatchEtag, string? taskId = null);

        public bool? Exists(ITracable tracer, string id, string? taskId = null);
    }
}
