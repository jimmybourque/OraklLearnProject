namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class ETagJsonStorage(string json, string eTag)
    {
        public string Json { get; set; } = json;
        public string ETag { get; set; } = eTag;
    }
}
