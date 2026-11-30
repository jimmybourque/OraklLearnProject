using JbtiEvolution.OraklLearn.Renderers.Pdf.Models;
using PdfSharpCore.Drawing;

namespace JbtiEvolution.OraklLearn.Renderers.Pdf.Rendering
{
    internal class SummaryRender(LayoutSettings layout, IPage page, StyleSettings styles)
    {
        private readonly LayoutSettings _layout = layout;
        private readonly IPage _page = page;
        private readonly StyleSettings _styles = styles;

        public void Render(string text)
        {
            _page.NewPage(false, true);

            // Draw the summary title
            _page.AxisY = _layout.MarginTop;
            double height = _styles.IntroConclusion.Height;

            _page.Graphic.DrawString(text, _styles.IntroConclusion, _styles.ColorSummaryTitle,
                new XRect(_page.AxisX, _page.AxisY, _page.Page.Width - _layout.MarginRight, height),
                XStringFormats.CenterLeft);
            _page.AxisY += height + 10;

            var rect = new XRect(0, _page.AxisY, _page.Page.Width, 100);
            _page.Graphic.DrawRoundedRectangle(null, _styles.ColorSummaryLine, rect.X, rect.Y, rect.Width, 4, 0, 0);

            _page.AxisY += 15;

            _page.AddFooter();
        }
    }
}
