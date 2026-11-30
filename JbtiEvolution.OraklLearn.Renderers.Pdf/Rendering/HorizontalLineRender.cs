using JbtiEvolution.OraklLearn.Renderers.Pdf.Models;
using PdfSharpCore.Drawing;

namespace JbtiEvolution.OraklLearn.Renderers.Pdf.Rendering
{
    internal class HorizontalLineRender(LayoutSettings layout, IPage page)
    {
        private readonly LayoutSettings _layout = layout;
        private readonly IPage _page = page;

        public void Render()
        {
            double ruleHeight = 10;
            _page.AxisY += ruleHeight / 2;

            _page.CheckPageBreak(ruleHeight);

            double xStart = _page.AxisX;
            double xEnd = _page.Page.Width - _layout.MarginRight;
            double yPos = _page.AxisY;

            XPen pen = new(XColors.Gray, 1.5);

            _page.Graphic.DrawLine(pen, xStart, yPos, xEnd, yPos);
            _page.AxisY += ruleHeight / 2;
        }
    }
}
