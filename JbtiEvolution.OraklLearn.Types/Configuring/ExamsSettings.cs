namespace JbtiEvolution.OraklLearn.Types.Configuring
{
    public class ExamsSettings
    {
        public int MatrixCategoriesXCount { get; set; }
        public int MatrixCategoriesYCount { get; set; }
        public int FlowMinStages { get; set; }
        public int FlowMaxStages { get; set; }
        public int LineLinkCount { get; set; }
        public ExamSettingsScores Scores { get; set; }
    }

    public class ExamSettingsScores
    {
        public int Scores { get; set; }
        public int Choices { get; set; }
        public int Select { get; set; }
        public int Text { get; set; }
        public int FindError { get; set; }
        public int Flow { get; set; }
        public int LineLink { get; set; }
        public int MatrixCategory { get; set; }
        public int WordBox { get; set; }
        public int YesNo { get; set; }
        public int Scrambled { get; set; }
        public int Intruder { get; set; }
    }
}
