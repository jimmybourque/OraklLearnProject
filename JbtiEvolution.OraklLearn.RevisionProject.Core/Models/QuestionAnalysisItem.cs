namespace JbtiEvolution.OraklLearn.RevisionProject.Core.Models
{
    public class QuestionAnalysisItem
    {
        public Guid Eid { get; set; }
        public Guid Bid { get; set; }
        public int ExamIndex { get; set; }
        public int QuestionIndex { get; set; }
        public string QuestionKind { get; set; } = "";
        public string QuestionText { get; set; } = "";
        public QuestionStatus Status { get; set; }
    }
}
