using JbtiEvolution.OraklLearn.Renderers.Pdf.Models;
using Markdig.Extensions.Tables;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using PdfSharpCore.Drawing;

namespace JbtiEvolution.OraklLearn.Renderers.Pdf
{
    internal class TableRender(LayoutSettings layout, IPage page, StyleSettings styles)
    {
        private readonly LayoutSettings _layout = layout;
        private readonly IPage _page = page;
        private readonly StyleSettings _styles = styles;

        public void Render(Table table)
        {
            double colSpacing = 0;
            double rowSpacing = 0;
            double cellPaddingX = 4, cellPaddingY = 0;
            int colCount = table.ColumnDefinitions.Count;

            double[] colWidths = GetColWidths(table, colCount, cellPaddingX);
            double tableWidth = colWidths.Sum() + (colCount - 1) * colSpacing;

            int rowCount = table.Count;
            double[] rowHeights = GetRowHeights(table, rowCount, cellPaddingY);

            double tableHeight = rowHeights.Sum() + (rowCount - 1) * rowSpacing;
            DrawTableBackground(_page.AxisX, _page.AxisY, tableWidth, tableHeight);

            DrawTableRows(table, _page.AxisX, _page.AxisY, colWidths, rowHeights, colSpacing, rowSpacing, cellPaddingX, cellPaddingY);

            _page.AxisY += tableHeight + rowSpacing;
        }

        private double[] GetColWidths(Table table, int colCount, double cellPaddingX)
        {
            double[] colWidths = new double[colCount];

            foreach (TableRow row in table.Cast<TableRow>())
            {
                int cellIndex = 0;

                foreach (TableCell cell in row.Cast<TableCell>())
                {
                    string text = ExtractText(cell);
                    double cellWidth = _page.Graphic.MeasureString(text, _styles.FontRegular).Width + 2 * cellPaddingX;
                    colWidths[cellIndex] = Math.Max(colWidths[cellIndex], cellWidth);
                    cellIndex++;
                }
            }

            return colWidths;
        }

        private double[] GetRowHeights(Table table, int rowCount, double cellPaddingY)
        {
            double[] rowHeights = new double[rowCount];
            int rowIndex = 0;

            foreach (TableRow row in table.Cast<TableRow>())
            {
                bool isHeader = rowIndex == 0;
                double rowHeight = 0;
                foreach (TableCell cell in row.Cast<TableCell>())
                {
                    string text = ExtractText(cell);
                    var sz = _page.Graphic.MeasureString(text, isHeader ? _styles.FontH4 : _styles.FontRegular);
                    rowHeight = Math.Max(rowHeight, sz.Height + 2 * cellPaddingY);
                }
                rowHeights[rowIndex] = rowHeight;
                rowIndex++;
            }

            return rowHeights;
        }

        private void DrawTableBackground(double x, double y, double width, double height)
        {
            var tableRect = new XRect(x, y, width, height);

            _page.Graphic.DrawRoundedRectangle(
                new XPen(XColors.Gray, _layout.BorderWidth),
                XBrushes.GhostWhite,
                tableRect.X, tableRect.Y, tableRect.Width + 1, tableRect.Height,
                _layout.CornerRadius1, _layout.CornerRadius1
            );
        }

        private void DrawTableRows(Table table, double x, double y, double[] colWidths, double[] rowHeights,
            double colSpacing, double rowSpacing, double cellPaddingX, double cellPaddingY)
        {
            double curY = y;
            int rowIndex = 0;

            foreach (TableRow row in table.Cast<TableRow>())
            {
                bool isHeader = rowIndex == 0;
                double rowHeight = rowHeights[rowIndex];
                double cellX = x;
                int colIndex = 0;

                foreach (TableCell cell in row.Cast<TableCell>())
                {
                    string text = ExtractText(cell);
                    DrawCell(cellX, curY, colWidths[colIndex], rowHeight, text, isHeader, cellPaddingX, cellPaddingY, colIndex);
                    cellX += colWidths[colIndex] + colSpacing;
                    colIndex++;
                }

                curY += rowHeight + rowSpacing;
                rowIndex++;
            }
        }

        private void DrawCell(double x, double y, double width, double height, string text, bool isHeader,
            double cellPaddingX, double cellPaddingY, int colIndex)
        {
            var rect = new XRect(x, y, width, height);

            if (isHeader)
            {
                _page.Graphic.DrawRoundedRectangle(null, XBrushes.LightSlateGray,
                    rect.X + 1, rect.Y + 1, rect.Width - 1, rect.Height - 1,
                    _layout.CornerRadius2, _layout.CornerRadius2);
            }

            var textBrush = isHeader ? XBrushes.White : XBrushes.Black;

            _page.Graphic.DrawString(
                text, isHeader ? _styles.FontH4 : _styles.FontRegular, textBrush,
                new XRect(x + cellPaddingX, y + cellPaddingY, width - 2 * cellPaddingX, height - 2 * cellPaddingY),
                XStringFormats.TopLeft
            );
        }

        private static string ExtractText(TableCell cell)
        {
            if (cell.FirstOrDefault() is ParagraphBlock pb && pb.Inline != null)
            {
                return string.Concat(pb.Inline.Select(i => i is LiteralInline li
                            ? li.Content.Text.Substring(li.Content.Start, li.Content.Length)
                            : ""));
            }

            return "";
        }
    }
}
