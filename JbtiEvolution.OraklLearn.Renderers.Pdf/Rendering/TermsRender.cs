using JbtiEvolution.OraklLearn.Renderers.Pdf.Models;
using PdfSharpCore.Drawing;
using System.Globalization;

namespace JbtiEvolution.OraklLearn.Renderers.Pdf.Rendering
{
    internal class TermsRender(LayoutSettings layout, IPage page, DataContext dataContext, StyleSettings styles)
    {
        private readonly LayoutSettings _layout = layout;
        private readonly IPage _page = page;
        private readonly StyleSettings _styles = styles;
        private readonly DataContext _dataContext = dataContext;

        public void Render()
        {
            // Get the section title according to the book language
            var backup = Thread.CurrentThread.CurrentUICulture;
            Thread.CurrentThread.CurrentUICulture = new CultureInfo(_dataContext.Book.Language);
            string title = PdfMessages.AppendixTerminologies;
            Thread.CurrentThread.CurrentUICulture = backup;

            new SummaryRender(_layout, _page, _styles).Render(title);
            _page.AxisY += 20;

            XBrush brush = XBrushes.Black;
            XPen pen = XPens.Black;
            XFont font = new("Calibri", 9);
            XFont fontBold = new("Calibri", 9, XFontStyle.Bold);

            var sortList = _dataContext.Acronyms.Keys.OrderBy(k => k);

            foreach (var sortKey in sortList)
            {
                string key = sortKey.Trim();
                string value = _dataContext.Acronyms[sortKey].Trim();
                key = string.Concat(char.ToUpper(key[0]), key.AsSpan(1).ToString());
                value = string.Concat(char.ToUpper(value[0]), value.AsSpan(1).ToString());

                double keyHeight = _page.Graphic.MeasureString(key, font).Height;
                double keyWidth = _page.Graphic.MeasureString(key, font).Width;

                double dashWidth = _page.Graphic.MeasureString("-", font).Width;

                // Available width for value (rest of page, after key + dash + spaces)
                double valueStartX = _layout.MarginLeft + keyWidth + 5 + dashWidth + 5;
                double availableWidth = _page.Page.Width - _layout.MarginRight - valueStartX;

                // Split value into lines
                List<string> valueLines = SplitTextToLines(value, font, availableWidth);

                double textHeight = keyHeight * valueLines.Count;
                _page.CheckPageBreak(textHeight);

                // 1st line: key, dash, first value part
                _page.AxisX = _layout.MarginLeft;
                _page.Graphic.DrawString(key, fontBold, brush,
                    new XRect(_page.AxisX, _page.AxisY, keyWidth, keyHeight),
                    XStringFormats.CenterLeft);
                _page.AxisX += keyWidth + 5;

                _page.Graphic.DrawString("-", fontBold, brush,
                    new XRect(_page.AxisX, _page.AxisY, dashWidth, keyHeight),
                    XStringFormats.CenterLeft);
                _page.AxisX += dashWidth + 5;

                _page.Graphic.DrawString(valueLines[0], font, brush,
                    new XRect(_page.AxisX, _page.AxisY, availableWidth, keyHeight),
                    XStringFormats.CenterLeft);

                // If there's more lines, draw them, starting at MarginLeft (below)
                for (int i = 1; i < valueLines.Count; i++)
                {
                    _page.AxisX = _layout.MarginLeft;
                    _page.AxisY += keyHeight;
                    _page.Graphic.DrawString(valueLines[i], font, brush,
                        new XRect(_page.AxisX, _page.AxisY, _page.Page.Width - _layout.MarginRight - _layout.MarginLeft, keyHeight),
                        XStringFormats.CenterLeft);
                }
                _page.AxisY += keyHeight + 1;
            }
        }

        // Helper function to split value text to fit available width
        private List<string> SplitTextToLines(string text, XFont font, double maxWidth)
        {
            var words = text.Split(' ');
            List<string> lines = [];
            string currentLine = "";

            foreach (var word in words)
            {
                string testLine = string.IsNullOrEmpty(currentLine) ? word : currentLine + " " + word;
                var size = _page.Graphic.MeasureString(testLine, font);

                if (size.Width <= maxWidth)
                    currentLine = testLine;
                else
                {
                    if (!string.IsNullOrEmpty(currentLine))
                        lines.Add(currentLine);

                    currentLine = word;
                }
            }

            if (!string.IsNullOrEmpty(currentLine))
                lines.Add(currentLine);

            return lines;
        }
    }
}