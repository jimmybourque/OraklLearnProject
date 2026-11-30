namespace JbtiEvolution.OraklLearn.RevisionProject.Core.Models
{
    public class Mention
    {
        public int ID { get; set; }
        public int Score { get; set; }
        public string Text { get; set; }
        public string[]? Persons { get; set; }
        public string[]? Enterprises { get; set; }
    }
}
