using JbtiEvolution.OraklLearn.Renderers.Pdf.Models;
using JbtiEvolution.OraklLearn.Types.Models;
using Markdig.Syntax;
using PdfSharpCore.Drawing;

namespace JbtiEvolution.OraklLearn.Renderers.Pdf.Rendering
{
    internal class QuoteRender(LayoutSettings layout, IPage page, IBlockRendering block)
    {
        private readonly LayoutSettings _layout = layout;
        private readonly IPage _page = page;
        private readonly IBlockRendering _block = block;

        public void Render(QuoteBlock quote)
        {
            double originalX = _page.AxisX;

            _page.AxisY += _layout.LineHeight;

            _page.CheckPageBreak(_layout.LineHeight);

            double barTop = _page.AxisY;
            _page.AxisX += 10;

            foreach (var subBlock in quote)
                _block.DrawBlock(subBlock);

            double barBottom = _page.AxisY;
            _page.AxisY = barBottom;

            XPen pen = new(XColors.Gray, 1.5);
            _page.Graphic.DrawLine(pen, _layout.MarginLeft, barTop, _layout.MarginLeft, barBottom);

            _page.AxisX = originalX;
            _page.AxisY += _layout.LineHeight;
            _page.CheckPageBreak(_layout.LineHeight);
        }
    }
}
