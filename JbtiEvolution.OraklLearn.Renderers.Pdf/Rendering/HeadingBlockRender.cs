using JbtiEvolution.OraklLearn.Renderers.Pdf.Models;
using JbtiEvolution.OraklLearn.Types.Models;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using PdfSharpCore.Drawing;
using System.Text;

namespace JbtiEvolution.OraklLearn.Renderers.Pdf.Rendering
{
    internal class HeadingBlockRender(LayoutSettings layout, IPage page, StyleSettings styles)
    {
        private readonly LayoutSettings _layout = layout;
        private readonly IPage _page = page;
        private readonly StyleSettings _styles = styles;

        public void Render(HeadingBlock heading)
        {
            _page.AxisY += _layout.LineHeight + 5;

            XFont headingFont = heading.Level switch
            {
                1 => _styles.FontH1,
                2 => _styles.FontH2,
                3 => _styles.FontH3,
                4 => _styles.FontH4,
                5 => _styles.FontH5,
                6 => _styles.FontH6,
                _ => _styles.FontRegular
            };

            double headHeight = headingFont.Size + 5;

            // Don't start a new head if the remaining space is not enough
            const int MIN_REMAINING_X = 25;
            _page.CheckPageBreak(headHeight + MIN_REMAINING_X);

            // Extract heading text
            string text = "";
            if (heading.Inline != null)
            {
                text = string.Concat(
                    heading.Inline.Select(i => i is LiteralInline li
                            ? li.Content.Text.Substring(li.Content.Start, li.Content.Length)
                            : ""));
            }

            // Calculate available width
            double left = _page.AxisX;
            double top = _page.AxisY;

            double availableWidth = _page.Page.Width - _layout.MarginRight - _page.AxisX;

            // Word wrapping
            var words = text.Split(' ');
            var lines = new List<string>();
            StringBuilder lineBuilder = new StringBuilder();

            foreach (var word in words)
            {
                string testLine = lineBuilder.Length == 0 ? word : $"{lineBuilder} {word}";
                var size = _page.Graphic.MeasureString(testLine, headingFont);

                if (size.Width <= availableWidth)
                {
                    // Fits in current line
                    lineBuilder.Append(lineBuilder.Length == 0 ? word : " " + word);
                }
                else
                {
                    // Too wide, start new line
                    if (lineBuilder.Length > 0)
                        lines.Add(lineBuilder.ToString());

                    lineBuilder.Clear();
                    lineBuilder.Append(word);
                }
            }

            // Add the last line
            if (lineBuilder.Length > 0)
                lines.Add(lineBuilder.ToString());

            // Draw each line
            foreach (var line in lines)
            {
                _page.Graphic.DrawString(line, headingFont, XBrushes.DarkSlateGray,
                    new XRect(left, top, availableWidth, headHeight),
                    XStringFormats.TopLeft);
                top += headHeight; // Move down for the next line
                _page.AxisY += headHeight;
            }
        }
    }
}
