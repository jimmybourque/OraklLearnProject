using JbtiEvolution.OraklLearn.Types.Models;

namespace JbtiEvolution.OraklLearn.Renderers.Pdf.Models
{
    public class DataContext
    {
        public Book Book { get; set; }
        public string Markdown { get; set; }
        public string LogoUrl { get; set; }
        public List<QuestionQuiz> Quiz { get; set; } = [];
        public Dictionary<string, string> Acronyms = [];
    }

    public class QuestionQuiz
    {
        public int No { get; set; }
        public List<QuestionAnswers> Questions { get; set; } = [];
    }

    public class QuestionAnswers
    {
        public int Question { get; set; }
        public string Answer { get; set; }
    }
}
