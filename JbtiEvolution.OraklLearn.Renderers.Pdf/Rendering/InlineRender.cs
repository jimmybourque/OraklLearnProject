using JbtiEvolution.OraklLearn.Renderers.Pdf.Models;
using JbtiEvolution.OraklLearn.Types.Models;
using Markdig.Syntax.Inlines;
using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;
using PdfSharpCore.Pdf.Annotations;

namespace JbtiEvolution.OraklLearn.Renderers.Pdf.Rendering
{
    internal class InlineRender(LayoutSettings layout, IPage page, StyleSettings styles)
    {
        private readonly LayoutSettings _layout = layout;
        private readonly IPage _page = page;
        private readonly StyleSettings _styles = styles;

        public bool TextJustify { get; set; } = true;

        public void Render(ContainerInline container, XFont defaultFont, double maxWidth)
        {
            double startX = _page.AxisX;

            var runs = new List<Chunk>();
            foreach (var inline in container)
                runs.AddRange(CollectRuns(inline, defaultFont, XBrushes.Black, false));

            // Collect into renderable lines, keeping explicit break info
            var lines = new List<(List<Chunk> Chunks, bool ExplicitBreak)>();
            var lineParts = new List<Chunk>();
            double curX = startX;

            foreach (var chunk in runs)
            {
                if (chunk.Text == "\n")
                {
                    if (lineParts.Count > 0)
                    {
                        lines.Add((new List<Chunk>(lineParts), true));
                        lineParts.Clear();
                    }
                    else
                    {
                        lines.Add((new List<Chunk>(), true));
                    }
                    curX = startX;
                    continue;
                }

                if (chunk.IsImage)
                {
                    if (lineParts.Count > 0)
                    {
                        lines.Add((new List<Chunk>(lineParts), false));
                        lineParts.Clear();
                    }

                    lineParts.Add(chunk);
                    lines.Add((new List<Chunk>(lineParts), false));
                    lineParts.Clear();
                }
                else
                {
                    string[] words = chunk.Text?.Split(' ') ?? [];
                    bool atLineStart = (lineParts.Count == 0);

                    for (int wi = 0; wi < words.Length; wi++)
                    {
                        string toAdd = (atLineStart ? "" : " ") + words[wi];
                        string concat = string.Concat(lineParts.Where(l => l.Text != null).Select(lp => lp.Text)) + toAdd;
                        double lineWidth = _page.Graphic.MeasureString(concat, chunk.Font).Width + (curX - startX);

                        if (lineWidth > maxWidth && lineParts.Count > 0)
                        {
                            lines.Add((new List<Chunk>(lineParts), false));
                            lineParts.Clear();
                            curX = startX;
                            atLineStart = true;
                            toAdd = words[wi];
                        }

                        lineParts.Add(new Chunk
                        {
                            Text = toAdd,
                            Font = chunk.Font,
                            Brush = chunk.Brush,
                            IsCode = chunk.IsCode,
                            LinkUrl = chunk.LinkUrl
                        });

                        atLineStart = false;
                    }
                }
            }
            if (lineParts.Count > 0)
                lines.Add((new List<Chunk>(lineParts), false));

            // Rendering: each line, justify if enabled, not last, not explicit break.
            for (int i = 0; i < lines.Count; i++)
            {
                var (chunks, explicitBreak) = lines[i];
                bool justify = TextJustify && (i < lines.Count - 1) && !explicitBreak;

                double h = DrawLineParts(chunks, startX, maxWidth, justify);
                _page.AxisY += h;
                _page.CheckPageBreak(h);
            }
        }

        private List<Chunk> CollectRuns(Inline inline, XFont font, XBrush brush, bool isCode, string? linkUrl = null)
        {
            var runs = new List<Chunk>();

            if (inline is LiteralInline lit)
            {
                string text = lit.Content.Text.Substring(lit.Content.Start, lit.Content.Length);
                runs.Add(new Chunk { Text = text, Font = font, Brush = brush, IsCode = isCode, LinkUrl = linkUrl });
            }
            else if (inline is EmphasisInline emph)
            {
                var emphFont = GetFontForEmphasis(font, emph);
                foreach (var child in emph)
                    runs.AddRange(CollectRuns(child, emphFont, brush, isCode, linkUrl));
            }
            else if (inline is CodeInline code)
            {
                var codeFont = new XFont("Consolas", font.Size, XFontStyle.Regular);
                runs.Add(new Chunk { Text = code.Content, Font = codeFont, Brush = XBrushes.Black, IsCode = true, LinkUrl = linkUrl });
            }
            else if (inline is LineBreakInline)
            {
                runs.Add(new Chunk { Text = "\n", Font = font, Brush = brush, IsCode = false, LinkUrl = linkUrl });
            }
            else if (inline is LinkInline link && link.IsImage)
            {
                string alt = "";
                if (link.FirstChild is LiteralInline imgAlt)
                    alt = imgAlt.Content.Text.Substring(imgAlt.Content.Start, imgAlt.Content.Length);
                runs.Add(new Chunk { Font = _styles.FontRegular, Text = alt, IsImage = true, ImageUrl = link.Url!, ImageAlt = alt });
            }
            else if (inline is LinkInline link2)
            {
                var linkBrush = XBrushes.Navy;
                foreach (var child in link2)
                    runs.AddRange(CollectRuns(child, font, linkBrush, isCode, link2.Url));
            }
            else if (inline is ContainerInline cont)
            {
                foreach (var child in cont)
                    runs.AddRange(CollectRuns(child, font, brush, isCode, linkUrl));
            }
            return runs;
        }

        private double DrawLineParts(List<Chunk> lineParts, double startX, double maxWidth, bool justify)
        {
            double maxHeight = _layout.LineHeight;

            // Only text (no code/image) and at least two visible words: eligible for justification
            bool canJustify =
                justify &&
                lineParts.Count >= 2 &&
                lineParts.All(c => !c.IsImage && !c.IsCode);

            if (canJustify)
            {
                var visibleChunks = new List<(Chunk chunk, string trimmedText)>();
                foreach (var chunk in lineParts)
                {
                    if (!string.IsNullOrWhiteSpace(chunk.Text))
                        visibleChunks.Add((chunk, chunk.Text.Trim()));
                }

                int gaps = visibleChunks.Count - 1;
                if (gaps > 0)
                {
                    double wordsWidth = visibleChunks.Sum(c =>
                        _page.Graphic.MeasureString(c.trimmedText, c.chunk.Font).Width);
                    double totalSpace = (maxWidth - (startX - _page.AxisX) - wordsWidth);
                    double extra = totalSpace / gaps;
                    double lx = startX;
                    for (int idx = 0; idx < visibleChunks.Count; idx++)
                    {
                        var (chunk, txt) = visibleChunks[idx];
                        if (string.IsNullOrWhiteSpace(txt)) continue;
                        _page.Graphic.DrawString(txt, chunk.Font, chunk.Brush, new XPoint(lx, _page.AxisY), XStringFormats.TopLeft);
                        double w = _page.Graphic.MeasureString(txt, chunk.Font).Width;
                        if (!string.IsNullOrEmpty(chunk.LinkUrl))
                            AddLinkAnnotation(lx, w, chunk.Font.Height, chunk.LinkUrl);
                        lx += w;
                        if (idx < gaps)
                            lx += extra;
                        maxHeight = Math.Max(maxHeight, chunk.Font.Height);
                    }
                    return maxHeight;
                }
            }

            // Fallback (left align, original code)
            double lx2 = startX;
            foreach (var chunk in lineParts)
            {
                if (chunk.IsImage && !string.IsNullOrEmpty(chunk.ImageUrl))
                {
                    float maxImageHeight = (float)(_layout.LineHeight * 2.5f);
                    float maxImageWidth = (float)(_page.Page.Width - _layout.MarginLeft - _layout.MarginRight - lx2);

                    var image = chunk.ImageUrl.LoadImageFromUrl();
                    if (image != null)
                    {
                        float iw = image.PixelWidth;
                        float ih = image.PixelHeight;
                        float sx = (float)Math.Min(1.0, maxImageWidth / iw);
                        float sy = (float)Math.Min(1.0, maxImageHeight / ih);
                        float scale = Math.Min(sx, sy);
                        float drawW = iw * scale;
                        float drawH = ih * scale;

                        _page.Graphic.DrawImage(image, lx2, _page.AxisY, drawW, drawH);

                        if (drawH > maxHeight)
                            maxHeight = drawH;

                        lx2 += drawW + 5;
                    }
                    else
                    {
                        _page.Graphic.DrawString("[Image: " + chunk.ImageAlt + "]", _styles.FontRegular, XBrushes.Red, new XPoint(lx2, _page.AxisY), XStringFormats.TopLeft);
                        double fallbackH = _page.Graphic.MeasureString("[Image: " + chunk.ImageAlt + "]", _styles.FontRegular).Height;

                        if (fallbackH > maxHeight)
                            maxHeight = fallbackH;

                        lx2 += _page.Graphic.MeasureString("[Image: " + chunk.ImageAlt + "]", _styles.FontRegular).Width + 5;
                    }
                }
                else if (chunk.IsCode)
                {
                    double w = _page.Graphic.MeasureString(chunk.Text, _styles.FontCode).Width;
                    double rectHeight = _styles.FontCode.Height;
                    double rectY = _page.AxisY;
                    double h = _styles.FontCode.Height;

                    _page.Graphic.DrawRoundedRectangle(XBrushes.GhostWhite,
                        lx2, rectY + 3, w + 1, rectHeight, _layout.CornerRadius1, _layout.CornerRadius1);
                    _page.Graphic.DrawRoundedRectangle(new XPen(XColors.Gray, _layout.BorderWidth),
                        lx2, rectY + 3, w + 1, rectHeight, _layout.CornerRadius1, _layout.CornerRadius1);

                    _page.Graphic.DrawString(chunk.Text.Trim(), _styles.FontCode, chunk.Brush,
                        new XPoint(lx2 + 3, _page.AxisY + 2.5),
                        XStringFormats.TopLeft);

                    if (h > maxHeight)
                        maxHeight = h;

                    lx2 += w;
                }
                else
                {
                    _page.Graphic.DrawString(chunk.Text, chunk.Font, chunk.Brush, new XPoint(lx2, _page.AxisY), XStringFormats.TopLeft);

                    double h = chunk.Font.Height;

                    if (h > maxHeight)
                        maxHeight = h;

                    double w = _page.Graphic.MeasureString(chunk.Text, chunk.Font).Width;

                    if (!string.IsNullOrEmpty(chunk.LinkUrl))
                        AddLinkAnnotation(lx2, w, chunk.Font.Height, chunk.LinkUrl);

                    lx2 += w;
                }
            }

            return maxHeight;
        }

        private void AddLinkAnnotation(double x, double width, double height, string url)
        {
            double yTop = _page.Page.Height - (_page.AxisY + height);
            double yBot = _page.Page.Height - _page.AxisY;

            var rect = new PdfRectangle(new XPoint(x, yTop), new XPoint(x + width, yBot));
            var link = new PdfLinkAnnotation() { Rectangle = rect, };
            var dict = new PdfDictionary(_page.Pdf);

            dict.Elements["/S"] = new PdfName("/URI");
            dict.Elements["/URI"] = new PdfString(url);
            link.Elements["/A"] = dict;

            _page.Page.Annotations.Add(link);
        }

        private static XFont GetFontForEmphasis(XFont baseFont, EmphasisInline emph)
        {
            XFontStyle style;
            if (emph.DelimiterCount == 2)
                style = XFontStyle.Bold;
            else if (emph.DelimiterCount == 3)
                style = XFontStyle.BoldItalic;
            else
                style = XFontStyle.Italic;
            return new XFont(baseFont.Name, baseFont.Size, style);
        }
    }
}