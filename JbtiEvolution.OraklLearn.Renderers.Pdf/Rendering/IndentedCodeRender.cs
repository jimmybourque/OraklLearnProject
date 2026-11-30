using JbtiEvolution.OraklLearn.Renderers.Pdf.Models;
using JbtiEvolution.OraklLearn.Types.Models;
using Markdig.Syntax;
using PdfSharpCore.Drawing;

namespace JbtiEvolution.OraklLearn.Renderers.Pdf.Rendering
{
    internal class IndentedCodeRender(LayoutSettings layout, IPage page, StyleSettings styles)
    {
        private readonly LayoutSettings _layout = layout;
        private readonly IPage _page = page;
        private readonly StyleSettings _styles = styles;

        public void Render(CodeBlock indentedCode)
        {
            string codeText = indentedCode.Lines.ToString();
            var sz = _page.Graphic.MeasureString(codeText, _styles.FontCode);

            double blockHeight = sz.Height + 8;
            _page.CheckPageBreak(blockHeight + 15);

            var rect = new XRect(_page.AxisX, _page.AxisY, _page.Page.Width - _layout.MarginLeft - _layout.MarginRight, sz.Height + 8);

            _page.Graphic.DrawRectangle(XBrushes.LightGray, rect);

            _page.Graphic.DrawString(codeText, _styles.FontCode, XBrushes.DarkSlateGray,
                new XPoint(_page.AxisX + 4, _page.AxisY + _styles.FontCode.Size + 2), 
                XStringFormats.TopLeft);

            _page.AxisY += sz.Height + 15;
        }
    }
}
