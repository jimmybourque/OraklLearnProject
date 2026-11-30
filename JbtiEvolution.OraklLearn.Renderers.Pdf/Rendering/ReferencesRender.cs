using JbtiEvolution.OraklLearn.Renderers.Pdf.Models;
using PdfSharpCore.Drawing;

namespace JbtiEvolution.OraklLearn.Renderers.Pdf.Rendering
{
    internal class ReferencesRender(LayoutSettings layout, IPage page, StyleSettings styles)
    {
        private readonly LayoutSettings _layout = layout;
        private readonly IPage _page = page;
        private readonly StyleSettings _styles = styles;


        public void Render(string text)
        {
            const double SPACING_WIDTH_CONTENT = 15;

            double initialY = _page.AxisY;

            DrawExternalReferencesRun(text, true);

            double listHeight = _page.AxisY - initialY;

            // Valid if the list can be drawn without exceeding the page height
            if (_page.Page.Height - _layout.MarginBottom - SPACING_WIDTH_CONTENT < _page.AxisY)
                _page.NewPage(true);

            _page.AxisY = _page.Page.Height - _layout.MarginTop - listHeight - SPACING_WIDTH_CONTENT;
            DrawExternalReferencesRun(text, false);
        }

        private void DrawExternalReferencesRun(string text, bool dryRun)
        {
            var items = ExternalReference.ParseList(text);

            if (items.Count > 0)
            {
                DrawText(_page.AxisX, PdfMessages.References, true, dryRun);
                _page.AxisY += 3;
                int index = 0;

                foreach (var item in items)
                {
                    index++;
                    List<string> lines = item.FriendlyDisplay().SplitSentence(135);

                    for (int iLine = 0; iLine < lines.Count; iLine++)
                    {
                        if (iLine == 0)
                            DrawText(_page.AxisX, $"{index}.", false, dryRun);

                        DrawText(_page.AxisX + 10, lines[iLine], true, dryRun);
                    }
                }
            }
        }

        private void DrawText(double x, string text, bool scaleY, bool dryRun)
        {
            if (!dryRun)
                _page.Graphic.DrawString(text, _styles.FontReference, XBrushes.Black,
                    new XRect(x, _page.AxisY, _page.Page.Width - _layout.MarginRight, _styles.FontReference.Height), XStringFormats.CenterLeft);

            if (scaleY)
                _page.AxisY += _styles.FontReference.Height;
        }
    }
}
