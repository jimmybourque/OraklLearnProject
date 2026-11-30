using JbtiEvolution.OraklLearn.Renderers.Pdf.Models;
using JbtiEvolution.OraklLearn.Types.Models;
using PdfSharpCore.Drawing;

namespace JbtiEvolution.OraklLearn.Renderers.Pdf.Rendering
{
    internal class QuizRender(LayoutSettings layout, IPage page, DataContext dataContext, StyleSettings styles)
    {
        const string TAG_SECTION = "section";

        private readonly LayoutSettings _layout = layout;
        private readonly IPage _page = page;
        private readonly StyleSettings _styles = styles;
        private readonly DataContext _dataContext = dataContext;
        public readonly QuestionQuiz _questionQuiz = new();

        public void Render(string parameters)
        {
           string[] values = parameters.Split("\n");

            if (!values.TryGetValue(TAG_SECTION, out string? secData) || !int.TryParse(secData, out int isection))
                throw new Exception("Section tag not found in quiz parameters.");

            var questions = _dataContext.Book.Sections[isection].Quiz?.Questions;
            if (questions == null || questions.Count == 0)
                throw new Exception($"Missing questions from the quiz (section={isection}).");

            _questionQuiz.No = isection;
            _dataContext.Quiz.Add(_questionQuiz);

            // Add header
            new SummaryRender(_layout, _page, _styles).Render($"{PdfMessages.Quiz.ToUpper()} {_questionQuiz.No}");
            _page.AxisY += 20;

            // Add questions
            DrawQuestions(questions);
        }

        private void DrawQuestions(List<QuizQuestion> questions)
        {
            int no = 0;

            const int QUESTION_SPACE = 15;
            const int ANSWER_SPACE = 3;

            XBrush brush = XBrushes.Black;
            XPen pen = XPens.Black;
            XFont font = new("Calibri", 10);
            XFont fontBold = new("Calibri", 10, XFontStyle.Bold);

            questions.Take(7).ToList().ForEach(question =>
            {
                no++;
                int correct = -1;
                string no_s = $"{no}. ";

                double numberWidth = _page.Graphic.MeasureString(no_s, fontBold).Width;
                double numberHeight = _page.Graphic.MeasureString(no_s, font).Height;

                _page.Graphic.DrawString(no_s, fontBold, brush,
                    new XRect(_page.AxisX, _page.AxisY, _page.Page.Width - _layout.MarginRight, numberHeight),
                    XStringFormats.CenterLeft);

                _page.Graphic.DrawString(question.Text, font, brush,
                    new XRect(_page.AxisX + numberWidth, _page.AxisY, _page.Page.Width - _layout.MarginRight, numberHeight),
                    XStringFormats.CenterLeft);
                _page.AxisY += numberHeight + ANSWER_SPACE;

                for (int ians = 0; ians < question.Answers.Count; ians++)
                {
                    double answerHeight = _page.Graphic.MeasureString(question.Answers[ians].Text, font).Height;
                    _page.AxisY += ANSWER_SPACE;

                    _page.Graphic.DrawEllipse(pen, null, _page.AxisX + numberWidth, _page.AxisY + 0.8, 12, 12);

                    _page.Graphic.DrawString(question.Answers[ians].Text, font, brush,
                        new XRect(_page.AxisX + numberWidth + ANSWER_SPACE + 14, _page.AxisY, _page.Page.Width - _layout.MarginRight, answerHeight),
                        XStringFormats.CenterLeft);
                    _page.AxisY += answerHeight;

                    if (question.Answers[ians].IsRight)
                        correct = ians;
                }

                _page.AxisY += QUESTION_SPACE;

                _questionQuiz.Questions.Add(new()
                {
                    Question = no,
                    Answer = $"{(char)('a' + correct)}"
                });
            });
        }
    }
}
