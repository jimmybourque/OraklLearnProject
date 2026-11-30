namespace JbtiEvolution.OraklLearn.Types.Configuring
{
    public class ProcessorSettings
    {
        public string Key { get; set; }

        [System.ComponentModel.DataAnnotations.Range(1, 60 * 60 * 24 * 7 /* 7 days */)]
        public int? MaxMessageAgeSeconds { get; set; }

        public Dictionary<string, string> Parameters { get; set; }
    }
}
