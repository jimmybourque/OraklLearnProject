namespace JbtiEvolution.OraklLearn.Indexer
{
    internal static class StringHelpers
    {
        /// <summary>
        /// Attempts to extract the GUID from the content storage ID. A file has a container 
        /// and an ID. The ID consists of the file name (the GUID) and its extension.
        /// </summary>
        /// <example>container/file.extension</example>
        internal static bool TryExtractFileId(this string storageId, out Guid id)
        {
            string name = storageId.Split('/', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? string.Empty;
            string prefix = name.Split('.', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? string.Empty;
            return Guid.TryParse(prefix, out id);
        }
    }
}
