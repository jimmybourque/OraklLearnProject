namespace JbtiEvolution.OraklLearn.RevisionProject.Core.Models
{
    internal class SectionChapterTracker
    {
        public Guid Bid { get; set; }
        public int? SectionIndex { get; set; }
        public int ChapterIndex { get; set; }

        public int QuestionCount { get; set; }
        public int NeedsReviewCount { get; set; }
        public int MasteredCount { get; set; }
    }
}
