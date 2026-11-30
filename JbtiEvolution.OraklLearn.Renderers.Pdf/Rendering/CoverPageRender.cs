using JbtiEvolution.OraklLearn.Connectors.AzureBlob;
using JbtiEvolution.OraklLearn.Renderers.Pdf.Models;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using PdfSharpCore.Drawing;

namespace JbtiEvolution.OraklLearn.Renderers.Pdf.Rendering
{
    internal class CoverPageRender(LayoutSettings layout, IPage page, DataContext dc,
        StyleSettings styles, AzBlobStorage storage, ITracable tracer)
    {
        private readonly LayoutSettings _layout = layout;
        private readonly IPage _page = page;
        private readonly DataContext _dataContext = dc;
        private readonly StyleSettings _styles = styles;
        private readonly AzBlobStorage _storage = storage;
        private readonly ITracable _tracer = tracer;

        private readonly double IMAGE_LEFT = layout.MarginLeft + 30;
        private const int IMAGE_TOP = 300;
        private const int TEXT_MARGIN_LEFT = 10;

        public void Render()
        {
            _page.AxisX = _layout.MarginLeft;
            _page.AxisY = _layout.MarginTop + 30;

            _page.Graphic.DrawRoundedRectangle(null, _styles.ColorCoverBackground, 0, 0, _page.Page.Width, _page.Page.Height, 0, 0);

            _page.Graphic.DrawRoundedRectangle(null, _styles.ColorCoverLine, IMAGE_LEFT - 3, 0, 4, _page.Page.Height, 0, 0);
            _page.Graphic.DrawRoundedRectangle(null, _styles.ColorCoverLine, 0, IMAGE_TOP + 4, _page.Page.Width, 4, 0, 0);

            if (!CanDrawBookImage())
                return;

            DrawBookTitle();
            DrawTags();
            DrawSummary();
            DrawMetaData();
            DrawBottomRightTriangle();

            if (!CanDrawLogo())
                return;
        }


        private void DrawMetaData()
        {
            _page.AxisX = IMAGE_LEFT + TEXT_MARGIN_LEFT;

            double availableWidth = _page.Page.Width - _page.AxisX - _page.AxisX; // Using 2 times AxisX will center the text.
            double fontHeight = _styles.FontCoverMetaData.Size;
            double y = _page.Page.Height - _layout.MarginBottom - (fontHeight * 3);

            void AddLine(string text)
            {
                _page.Graphic.DrawString(text, _styles.FontCoverMetaData, _styles.ColorCoverMetaData,
                    new XRect(_page.AxisX, y, availableWidth, fontHeight),
                    XStringFormats.CenterLeft);

                y += fontHeight;
            }

            AddLine($"BID {_dataContext.Book.Bid}, {_dataContext.Book.Created.ToShortDateString()}");

            if (_dataContext.Book.AudioUri?.Uri != null)
                AddLine(PdfMessages.AudioEnabled);
        }

        /// <summary>
        /// Draws the tags associated with the book on the cover page.
        /// </summary>
        private void DrawTags()
        {
            _page.AxisX = IMAGE_LEFT + TEXT_MARGIN_LEFT;

            var tags = _dataContext.Book.Tags;
            if (tags == null || tags.Length == 0)
                return;

            double availableWidth = _page.Page.Width - _page.AxisX - _page.AxisX; // Using 2 times AxisX will center the text.
            double headHeight = _styles.FontTag.Size;

            string separator = " ";
            XFont font = _styles.FontTag;

            // 1. First, calculate the width for each tag (including the separator)
            List<string> tagList = new(tags.Length);
            List<double> tagWidths = new(tags.Length);

            for (int i = 0; i < tags.Length; i++)
            {
                string tagWithHash = "#" + tags[i];
                tagList.Add(tagWithHash);
                // Add a space if not first
                string testTag = (i == 0 ? "" : separator) + tagWithHash;
                double width = _page.Graphic.MeasureString(testTag, font).Width;
                tagWidths.Add(width);
            }

            // 2. Calculate total width
            double totalWidth = tagWidths.Sum();

            // Estimate number of lines needed (minimum)
            int minLines = (int)Math.Ceiling(totalWidth / availableWidth);
            minLines = Math.Max(1, minLines);

            // 3. Calculate approximately equal number of tags per line
            int totalTags = tags.Length;
            int baseTagsPerLine = totalTags / minLines;
            int remainder = totalTags % minLines; // some lines get one extra

            List<List<string>> tagLines = [];
            List<List<double>> tagWidthLines = [];

            int tagIndex = 0;
            for (int line = 0; line < minLines; line++)
            {
                int tagsThisLine = baseTagsPerLine + (line < remainder ? 1 : 0);

                List<string> thisLineTags = [];
                List<double> thisLineWidths = [];

                for (int t = 0; t < tagsThisLine && tagIndex < totalTags; t++, tagIndex++)
                {
                    thisLineTags.Add(tagList[tagIndex]);
                    thisLineWidths.Add(tagWidths[tagIndex]);
                }

                tagLines.Add(thisLineTags);
                tagWidthLines.Add(thisLineWidths);
            }

            // 4. Now, pack tags to avoid overflow on each line (some small lines may occur)
            List<string> finalLines = [];

            foreach (var lineTags in tagLines)
            {
                string lineStr = lineTags[0];
                double lineWidth = _page.Graphic.MeasureString(lineTags[0], font).Width;

                for (int i = 1; i < lineTags.Count; i++)
                {
                    string testTag = separator + lineTags[i];
                    double thisWidth = _page.Graphic.MeasureString(testTag, font).Width;

                    if (lineWidth + thisWidth <= availableWidth)
                    {
                        lineStr += separator + lineTags[i];
                        lineWidth += thisWidth;
                    }
                    else
                    {
                        // If over, finalize this line and start a new
                        finalLines.Add(lineStr);
                        lineStr = lineTags[i];
                        lineWidth = _page.Graphic.MeasureString(lineTags[i], font).Width;
                    }
                }

                if (!string.IsNullOrWhiteSpace(lineStr))
                    finalLines.Add(lineStr);
            }

            // 5. Draw each line
            foreach (var line in finalLines)
            {
                _page.Graphic.DrawString(line, font, _styles.ColorCoverTextRegular,
                    new XRect(_page.AxisX, _page.AxisY, availableWidth, headHeight),
                    XStringFormats.CenterLeft);

                _page.AxisY += headHeight + 2;
            }

            _page.AxisY += 25;
        }

        private void DrawSummary()
        {
            _page.AxisX = IMAGE_LEFT + TEXT_MARGIN_LEFT;

            // Display the summary text, justify and centered
            double availableWidth = _page.Page.Width - _page.AxisX - _page.AxisX; // Using 2 times AxisX will center the text.
            var contentRows = _dataContext.Book.Summary!.SplitTextByWidth(_page.Graphic, _styles.FontRegular, availableWidth);
     
            double lineHeight = Math.Max(_styles.FontRegular.Height, _styles.FontRegular.Size * _layout.Interline);

            for (int irow = 0; irow < contentRows.Count; irow++)
            {
                contentRows[irow].DrawJustifiedText(_page.Graphic, _styles.FontRegular, _styles.ColorCoverTextRegular,
                   _page.AxisX, _page.AxisY + lineHeight, availableWidth,
                    /* lastLine */ irow == contentRows.Count - 1);

                _page.AxisY += lineHeight;
            }
        }

        private bool CanDrawBookImage()
        {
            // Book's image
            if (_dataContext.Book.ImageUri?.Uri != null)
            {
                _tracer.TraceEvent(Severity.Information, PdfCodes.RetrievingBookImage, PdfMessages.RetrievingBookImage);

                float maxSize = 400;

                using Stream bytes = _storage.ReadStream(_tracer, _dataContext.Book.ImageUri.Uri);

                if (bytes == null)
                {
                    _tracer.TraceEvent(Severity.Error, PdfCodes.BookImageNotFound,
                        string.Format(PdfMessages.BookImageNotFound, _dataContext.Book.ImageUri?.Uri));
                    return false;
                }

                XImage image = XImage.FromStream(() => bytes);
                image.PrepareImage(maxSize, out float? drawW, out float? drawH);

                if (image != null && drawW.HasValue && drawH.HasValue)
                    _page.Graphic.DrawImage(image, IMAGE_LEFT + 1, IMAGE_TOP - drawH.Value + 4, drawW.Value, drawH.Value);

                _page.AxisY += drawH!.Value + 15;
            }

            return true;
        }

        private bool CanDrawLogo()
        {
            XFont font = new("Arial", 8, XFontStyle.Regular);
            double textHeight = font.Size;

            // Get the section title according to the book language
            var backup = Thread.CurrentThread.CurrentUICulture;
            Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo(_dataContext.Book.Language);
            string text = PdfMessages.GeneratedBy;
            Thread.CurrentThread.CurrentUICulture = backup;


            if (!string.IsNullOrWhiteSpace(_dataContext.LogoUrl))
            {
                _tracer.TraceEvent(Severity.Information, PdfCodes.RetrievingLogo, PdfMessages.RetrievingLogo);

                float maxSize = 60;

                using Stream stm = _storage.ReadStream(_tracer, _dataContext.LogoUrl);

                if (stm == null)
                {
                    _tracer.TraceEvent(Severity.Error, PdfCodes.LogoNotFound,
                        string.Format(PdfMessages.LogoNotFound, _dataContext.LogoUrl));
                    return false;
                }

                XImage image = XImage.FromStream(() => stm);
                image.PrepareImage(maxSize, out float? drawW, out float? drawH);

                if (image != null && drawW.HasValue && drawH.HasValue)
                {
                    double left = _page.Page.Width - _layout.MarginRight - drawW.Value;

                    _page.Graphic.DrawImage(image,
                        left,
                        _page.Page.Height - _layout.MarginBottom - drawH.Value - textHeight,
                        drawW.Value, drawH.Value);

                    double textWidth = _page.Graphic.MeasureString(text, font).Width;

                    _page.Graphic.DrawString(text, font, _styles.LogoText,
                        new XRect(left + (drawW.Value / 2) - (textWidth / 2),
                                _page.Page.Height - _layout.MarginBottom - textHeight,
                                textWidth, textHeight),
                        XStringFormats.Center);
                }
            }

            return true;
        }

        private void DrawBottomRightTriangle()
        {
            double side = 25;
            double w = _page.Page.Width;
            double h = _page.Page.Height;

            var topRight = new[] { new XPoint(w, 0), new XPoint(w, side), new XPoint(w - side, 0) };
            var bottomRight = new[] { new XPoint(w, h), new XPoint(w - side, h), new XPoint(w, h - side) };

            _page.Graphic.DrawPolygon(_styles.ColorCoverLine, topRight, XFillMode.Winding);
            _page.Graphic.DrawPolygon(_styles.ColorCoverLine, bottomRight, XFillMode.Winding);
        }

        private void DrawBookTitle()
        {
            _page.AxisY = IMAGE_TOP + 18;
            _page.AxisX = IMAGE_LEFT + TEXT_MARGIN_LEFT;

            double availableWidth = _page.Page.Width - _page.AxisX - _page.AxisX; // Using 2 times AxisX will center the text.

            // Book's image
            if (!string.IsNullOrWhiteSpace(_dataContext.Book.Title))
            {
                // Split the title into multiple lines if it's too long
                List<string> rows = _dataContext.Book.Title.SplitTextByWidth(_page.Graphic, _styles.FontCoverBookTitle, availableWidth);

                foreach (string row in rows)
                {
                    double headHeight = _styles.FontSection.Size;

                    _page.Graphic.DrawString(row, _styles.FontCoverBookTitle, _styles.ColorCoverTextRegular,
                        new XRect(IMAGE_LEFT + TEXT_MARGIN_LEFT, _page.AxisY,
                                _page.Page.Width - _layout.MarginLeft - _layout.MarginRight, headHeight),
                        XStringFormats.CenterLeft);

                    _page.AxisY += _styles.FontCoverBookTitle.Size;
                }
            }
        }
    }
}
