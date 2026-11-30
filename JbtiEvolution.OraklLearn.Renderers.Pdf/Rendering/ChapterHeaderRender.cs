using JbtiEvolution.OraklLearn.Connectors.AzureBlob;
using JbtiEvolution.OraklLearn.Renderers.Pdf.Models;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using PdfSharpCore.Drawing;

namespace JbtiEvolution.OraklLearn.Renderers.Pdf.Rendering
{
    internal class ChapterHeaderRender(LayoutSettings layout, IPage page, StyleSettings styles,
        AzBlobStorage storage, ITracable tracer)
    {
        const string TAG_IMAGE = "image";
        const string TAG_CHAPTER = "chapter";
        const string TAG_CHAPTER_NO = "chapterNo";
        const string TAG_SECTION = "section";

        private readonly LayoutSettings _layout = layout;
        private readonly IPage _page = page;
        private readonly StyleSettings _styles = styles;
        private readonly AzBlobStorage _storage = storage;
        private readonly ITracable _tracer = tracer;


        /// <summary>
        /// Draws a chapter header with an optional image and chapter/section information.
        /// </summary>
        public void Render(string text)
        {
            _page.NewPage(true, true);
            _page.AxisY = _layout.MarginTop;

            string[] values = text.Split("\n");

            XImage? image = null;
            float? drawW = null;
            float? drawH = null;

            if (values.TryGetValue(TAG_IMAGE, out string? data))
            {
                _tracer.TraceEvent(Severity.Information, PdfCodes.RetrievingChapterImage, PdfMessages.RetrievingChapterImage);

                int maxSize = 250;
                using Stream bytes = _storage.ReadStream(_tracer, data!);

                if (bytes == null)
                {
                    _tracer.TraceEvent(Severity.Error, PdfCodes.ChapterImageNotFound,
                        string.Format(PdfMessages.ChapterImageNotFound, data));
                    return;
                }

                image = XImage.FromStream(() => bytes);
                image.PrepareImage(maxSize, out drawW, out drawH);
            }

            if (values.TryGetValue(TAG_CHAPTER, out data))
            {
                double rectHeight = values.TryGetValue(TAG_IMAGE, out _) ? 150 : 80;
                double imageScaleY = drawH.HasValue ? drawH.Value - 100 : 0;

                var rect = new XRect(0, _page.AxisY + imageScaleY, _page.Page.Width, rectHeight);
                _page.Graphic.DrawRoundedRectangle(new XPen(_styles.ColorChapterRibbon, _layout.BorderWidth), _styles.ColorChapterRibbon,
                    rect.X, rect.Y, rect.Width, rect.Height, 0, 0);

                double textYCursor = values.TryGetValue(TAG_IMAGE, out _) ? drawH!.Value + 45 : 60;

                _page.Graphic.DrawString(data, _styles.FontChapter, _styles.ColorChapterTitle1,
                    new XRect(_page.AxisX, textYCursor - (_styles.FontChapter.Size / 2), _page.Page.Width - _layout.MarginRight, 40),
                    XStringFormats.CenterLeft);

                if (values.TryGetValue(TAG_CHAPTER_NO, out data))
                {
                    _page.Graphic.DrawString(data, _styles.FontChapterNo, _styles.ColorChapterTitle2,
                        new XRect(_page.AxisX, textYCursor + 10 - (_styles.FontChapterNo.Size / 2), _page.Page.Width - _layout.MarginRight - _layout.MarginRight, 40),
                        XStringFormats.CenterRight);
                }

                if (values.TryGetValue(TAG_SECTION, out data))
                {
                    _page.Graphic.DrawString(data, _styles.FontChapterSection, _styles.ColorChapterTitle2,
                        new XRect(_page.AxisX, textYCursor + 15 - (_styles.FontChapterSection.Size / 2), _page.Page.Width - _layout.MarginRight, 40),
                        XStringFormats.CenterLeft);
                }

                _page.AxisY = rect.Top + rect.Height + 20;
            }

            if (image != null && drawW.HasValue && drawH.HasValue)
            {
                _page.Graphic.DrawImage(image, _layout.MarginLeft, _layout.MarginTop, drawW.Value, drawH.Value);
            }
        }
    }
}
