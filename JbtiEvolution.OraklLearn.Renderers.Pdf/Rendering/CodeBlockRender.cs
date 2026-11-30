using JbtiEvolution.OraklLearn.Renderers.Pdf.Models;
using JbtiEvolution.OraklLearn.Types.Models;
using Markdig.Syntax;
using PdfSharpCore.Drawing;

namespace JbtiEvolution.OraklLearn.Renderers.Pdf.Rendering
{
    internal class CodeBlockRender(LayoutSettings layout, IPage page, StyleSettings styles)
    {
        private readonly LayoutSettings _layout = layout;
        private readonly IPage _page = page;
        private readonly StyleSettings _styles = styles;

        public void Render(FencedCodeBlock code)
        {
            _page.AxisY += _layout.LineHeight;

            double codeLineHeight = _styles.FontCode.Height;
            double codeHeaderHeight = 12;
            double contentX = _page.AxisX + 7;
            double maxLineWidth = _page.Page.Width - _layout.MarginLeft - _layout.MarginRight - 14; // 7 left/right padding

            // DRY RUN to get total height
            double totalHeight = GetWrappedCodeBlockHeight(code, maxLineWidth, codeLineHeight, codeHeaderHeight);

            string info = string.IsNullOrEmpty(code.Info) ? "" : code.Info.Trim();
            _page.CheckPageBreak(totalHeight + 6);

            // Main rectangle based on totalHeight
            var rect = new XRect(_page.AxisX, _page.AxisY,
                _page.Page.Width - _layout.MarginLeft - _layout.MarginRight,
                totalHeight
            );

            // Draw backgrounds, header, etc (unchanged)
            _page.Graphic.DrawRoundedRectangle(
                new XPen(XColors.LightSlateGray, _layout.BorderWidth), XBrushes.GhostWhite,
                rect.X, rect.Y, rect.Width, rect.Height, _layout.CornerRadius1, _layout.CornerRadius1);

            if (!string.IsNullOrEmpty(info))
            {
                var headerRect = new XRect(_page.AxisX, _page.AxisY, rect.Width, codeHeaderHeight + 2);

                _page.Graphic.DrawRoundedRectangle(new XPen(XColors.LightSlateGray, _layout.BorderWidth), XBrushes.LightSlateGray,
                    headerRect.X, headerRect.Y, headerRect.Width, headerRect.Height, _layout.CornerRadius2, _layout.CornerRadius2);

                var headerFont = new XFont("Consolas", 10, XFontStyle.Bold);

                _page.Graphic.DrawString(info, headerFont, XBrushes.White,
                    new XPoint(_page.AxisX + 3, _page.AxisY + codeHeaderHeight / 2 + 1), XStringFormats.CenterLeft);
            }

            // DRAW LOOP (with wrapping, similar to dry run)
            string codeText = code.Lines.ToString();
            var lines = codeText.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            double currentY = _page.AxisY + codeHeaderHeight + 6;

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                int startIdx = 0;

                while (startIdx < line.Length)
                {
                    int length = line.Length - startIdx;
                    string subStr = line.Substring(startIdx, length);
                    double w = _page.Graphic.MeasureString(subStr, _styles.FontCode).Width;

                    if (w <= maxLineWidth)
                    {
                        _page.Graphic.DrawString(subStr, _styles.FontCode, XBrushes.DarkSlateGray,
                            new XPoint(contentX, currentY), XStringFormats.TopLeft);
                        currentY += codeLineHeight;
                        break;
                    }

                    int cutLen = length;

                    while (cutLen > 0)
                    {
                        subStr = line.Substring(startIdx, cutLen);
                        w = _page.Graphic.MeasureString(subStr, _styles.FontCode).Width;
                        if (w <= maxLineWidth)
                            break;
                        cutLen--;
                    }

                    if (cutLen == 0)
                        cutLen = 1;

                    subStr = line.Substring(startIdx, cutLen);

                    _page.Graphic.DrawString(subStr, _styles.FontCode, XBrushes.DarkSlateGray,
                        new XPoint(contentX, currentY), XStringFormats.TopLeft);

                    startIdx += cutLen;
                    currentY += codeLineHeight;
                }

                if (line.Length == 0)
                    currentY += codeLineHeight; // for blank lines
            }

            _page.AxisY += totalHeight + 5;
        }

        private double GetWrappedCodeBlockHeight(FencedCodeBlock code, double maxLineWidth, double codeLineHeight, double codeHeaderHeight)
        {
            string codeText = code.Lines.ToString();
            var lines = codeText.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

            // Calculate the number of visual lines
            int visualLineCount = 0;

            foreach (var line in lines)
            {
                int startIdx = 0;

                while (startIdx < line.Length)
                {
                    int length = line.Length - startIdx;
                    string subStr = line.Substring(startIdx, length);
                    double w = _page.Graphic.MeasureString(subStr, _styles.FontCode).Width;

                    if (w <= maxLineWidth)
                    {
                        visualLineCount += 1;
                        break;
                    }

                    // Find how many characters can fit
                    int cutLen = length;

                    while (cutLen > 0)
                    {
                        subStr = line.Substring(startIdx, cutLen);
                        w = _page.Graphic.MeasureString(subStr, _styles.FontCode).Width;

                        if (w <= maxLineWidth)
                            break;

                        cutLen--;
                    }

                    if (cutLen == 0)
                        cutLen = 1; // fallback

                    visualLineCount += 1;
                    startIdx += cutLen;
                }
                if (line.Length == 0)
                    visualLineCount += 1; // for blank lines
            }

            // Add header and padding (match what you use in your renderer)
            double blockHeight = visualLineCount * codeLineHeight + codeHeaderHeight + 12; // 12 for bottom padding (adjust as you like)
            return blockHeight;
        }
    }
}
