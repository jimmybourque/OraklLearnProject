using JbtiEvolution.OraklLearn.Renderers.Pdf.Models;
using Markdig.Syntax;

namespace JbtiEvolution.OraklLearn.Renderers.Pdf.Rendering
{
    internal class ParagraphRender(LayoutSettings layout, IPage page, StyleSettings styles)
    {
        private readonly LayoutSettings _layout = layout;
        private readonly IPage _page = page;
        private readonly StyleSettings _styles = styles;

        public void Render(ParagraphBlock para)
        {
            _page.AxisY += _layout.LineHeight;

            _page.CheckPageBreak(_layout.LineHeight);

            if (para.Inline != null)
            {
                InlineRender render = new(_layout, _page, _styles);
                render.TextJustify = true;
                render.Render(para.Inline, _styles.FontRegular, _page.Page.Width - _layout.MarginLeft - _layout.MarginRight);
            }
        }
    }
}
