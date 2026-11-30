using JbtiEvolution.OraklLearn.Renderers.Pdf;
using JbtiEvolution.OraklLearn.Renderers.Pdf.Models;
using JbtiEvolution.OraklLearn.Renderers.Pdf.Rendering;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using PdfSharpCore.Drawing;

internal class ListRender(LayoutSettings layout, IPage page, StyleSettings styles, IBlockRendering blockRenderer)
{
    private readonly LayoutSettings _layout = layout;
    private readonly IPage _page = page;
    private readonly StyleSettings _styles = styles;
    private readonly IBlockRendering _blockRenderer = blockRenderer;

    // Mock: you NEED to implement this to return the measured height (in points) of rendering the inline paragraph! 
    private double MeasureParagraphHeight(ContainerInline inline, XFont font, double availableWidth)
    {
        // -- Implement using your InlineRender, maybe re-use your actual drawing logic in "measure" mode.
        // For the example: let's just estimate single line
        // In practice: calculate how many lines by splitting at word boundaries, measuring each chunk until width is full, etc.
        int lineCount = 1; // This should be set according to real line wrap logic!
        return lineCount * _layout.LineHeight;
    }

    public void Render(ListBlock lb)
    {
        _page.AxisY += _layout.LineHeight;
        int index = 1;
        double originalX = _page.AxisX;

        _page.AxisX = originalX + (lb.IsOrdered ? _layout.NumberIndent : _layout.BulletIndent);

        foreach (ListItemBlock item in lb.Cast<ListItemBlock>())
        {
            string bullet = lb.IsOrdered ? $"{index++}. " : "• ";
            Block? firstBlock = item.FirstOrDefault();

            // Measuring height is needed before drawing
            double itemHeight = _layout.LineHeight; // For bullet itself
            if (firstBlock is ParagraphBlock paragraph)
            {
                if (paragraph.Inline != null)
                {
                    itemHeight += MeasureParagraphHeight(paragraph.Inline, _styles.FontRegular,
                        _page.Page.Width - _page.AxisX - _layout.MarginRight);
                }
                else
                {
                    itemHeight += _layout.LineHeight;
                }
            }

            // If drawing would spill over page, start a new page before drawing this item!
            if (_page.AxisY + itemHeight > _page.Page.Height - _layout.MarginBottom)
            {
                _page.NewPage();
                _page.AxisY = _layout.MarginTop;
            }

            // Draw bullet
            _page.CheckPageBreak(_layout.LineHeight);
            _page.AxisX = originalX + (lb.IsOrdered ? _layout.NumberIndent : _layout.BulletIndent);

            _page.Graphic.DrawString(bullet, _styles.FontRegular, XBrushes.Black,
                new XPoint(originalX, _page.AxisY),
                XStringFormats.TopLeft);

            if (firstBlock is null)
            {
                _page.AxisY += _layout.LineHeight;
                _page.CheckPageBreak(_layout.LineHeight);
                _page.AxisX = originalX + (lb.IsOrdered ? _layout.NumberIndent : _layout.BulletIndent);

                continue;
            }

            if (firstBlock is ParagraphBlock paragraphToRender)
            {
                if (paragraphToRender.Inline != null)
                {
                    new InlineRender(_layout, _page, _styles).Render(paragraphToRender.Inline, _styles.FontRegular,
                        _page.Page.Width - _page.AxisX - _layout.MarginRight);
                }
                else
                {
                    _page.AxisY += _layout.LineHeight;
                    _page.CheckPageBreak(_layout.LineHeight);
                    _page.AxisX = originalX + (lb.IsOrdered ? _layout.NumberIndent : _layout.BulletIndent);
                }
            }
            else
            {
                _blockRenderer.DrawBlock(firstBlock);
            }
        }

        _page.AxisX = originalX;
    }
}
