using JbtiEvolution.OraklLearn.Renderers.Pdf.Models;
using JbtiEvolution.OraklLearn.Types.Models;
using Markdig.Syntax;
using PdfSharpCore.Drawing;

namespace JbtiEvolution.OraklLearn.Renderers.Pdf.Rendering
{
    internal class SectionPageRender(IPage page, StyleSettings styles)
    {
        private readonly IPage _page = page;
        private readonly StyleSettings _styles = styles;

        /// <summary>
        /// Draws a section page with a centered title and a word "SECTION" above it.
        /// </summary>
        public void Render(string text)
        {
            _page.NewPage(false);

            double VERTICAL_SCALE = 20;

            // Create an entire background rectangle for the section page
            _page.Graphic.DrawRoundedRectangle(null, _styles.ColorSectionBackground, 0, 0, _page.Page.Width, _page.Page.Height, 0, 0);


            var rect = new XRect(0, (_page.Page.Height / 2) - VERTICAL_SCALE - 50, _page.Page.Width, 100);
            _page.Graphic.DrawRoundedRectangle(null, _styles.ColorSectionRibbon, rect.X, rect.Y, rect.Width, rect.Height, 0, 0);

            // Split the title into multiple lines if it's too long
            List<string> rows = [];
            if (text!.Length > 50)
                rows = text.SplitSentence(40);
            else
                rows.Add(text);


            // Calculate the total height of the section and center it vertically
            double totalHeight = (_styles.FontSection.Size * rows.Count) + ((rows.Count - 1) * 5);
            double sectionY = (_page.Page.Height / 2) - VERTICAL_SCALE - (totalHeight / 2);


            // Draw the section title centered
            foreach (string row in rows)
            {
                double headHeight = _styles.FontSection.Size;
                _page.Graphic.DrawString(row, _styles.FontSection, _styles.ColorSectionTitle,
                    new XRect(0, sectionY, _page.Page.Width, headHeight), XStringFormats.Center);

                sectionY += _styles.FontSection.Size + 5; // Add some spacing between lines
            }

            _page.AddFooter();
        }
    }
}
