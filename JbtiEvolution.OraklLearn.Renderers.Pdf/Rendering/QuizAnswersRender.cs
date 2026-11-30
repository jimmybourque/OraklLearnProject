using JbtiEvolution.OraklLearn.Renderers.Pdf.Models;
using PdfSharpCore.Drawing;

namespace JbtiEvolution.OraklLearn.Renderers.Pdf.Rendering
{
    internal class QuizAnswersRender(LayoutSettings layout, IPage page, DataContext dataContext, StyleSettings styles)
    {
        private readonly LayoutSettings _layout = layout;
        private readonly IPage _page = page;
        private readonly StyleSettings _styles = styles;
        private readonly DataContext _dataContext = dataContext;

        public void Render()
        {
            // Get the section title according to the book language
            var backup = Thread.CurrentThread.CurrentUICulture;
            Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo(_dataContext.Book.Language);
            string title = PdfMessages.AppendixQuizAnswers;
            Thread.CurrentThread.CurrentUICulture = backup;

            new SummaryRender(_layout, _page, _styles).Render(title);
            _page.AxisY += 20;

            XBrush brush = XBrushes.Black;
            XPen pen = XPens.Black;
            XFont font = new("Calibri", 10);
            XFont fontBold = new("Calibri", 10, XFontStyle.Bold);

            _dataContext.Quiz.ForEach(q =>
            {
                string title = $"{PdfMessages.Quiz} {q.No}";
                double titleHeight = _page.Graphic.MeasureString(title, font).Height;

                _page.AxisX = _layout.MarginLeft;
                _page.CheckPageBreak(titleHeight);

                _page.Graphic.DrawString(title, fontBold, brush,
                    new XRect(_page.AxisX, _page.AxisY, _page.Page.Width - _layout.MarginRight, titleHeight),
                    XStringFormats.CenterLeft);
                _page.AxisY += titleHeight;

                q.Questions.ForEach(ans =>
                {
                    string answer = $"{ans.Question}. {ans.Answer}";
                    double answerWidth = _page.Graphic.MeasureString(answer, font).Width;
                    _page.CheckPageBreak(titleHeight);

                    _page.Graphic.DrawString(answer, font, brush,
                        new XRect(_page.AxisX, _page.AxisY, _page.Page.Width - _layout.MarginRight, titleHeight),
                        XStringFormats.CenterLeft);

                    _page.AxisX += answerWidth + 10;
                });

                _page.AxisY += titleHeight + 15;
            });
        }
    }
}
