using JbtiEvolution.OraklLearn.Renderers.Pdf.Models;
using JbtiEvolution.OraklLearn.Types.Models;
using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;

namespace JbtiEvolution.OraklLearn.Renderers.Pdf.Rendering
{
    internal class TableOfContentRender(LayoutSettings layout, IPage page, DataContext dc, StyleSettings styles)
    {
        private class Link
        {
            public XRect Rect;
            public int DestinationPage;
            public PdfPage Page;
            public XGraphics Graphic;
        }

        private readonly LayoutSettings _layout = layout;
        private readonly IPage _page = page;
        private readonly DataContext _dataContext = dc;
        private readonly StyleSettings _styles = styles;
        private int _currentPageIndex;
        private readonly List<Link> _links = [];

        private int _pageScaling = 0;
        private const int BASE_PAGE_SCALING_BEFORE_TOC = 2;

        public void Render()
        {
            if (_page.TocEnabledAt == -1)
                throw new Exception(PdfMessages.NoTocEnabled);

            _currentPageIndex = _page.NewPage(true, false, _page.TocEnabledAt);

            DrawHeader();
            DrawTableOfContents(_dataContext.Book.Sections);
            ApplyPageLinks();
        }

        /// <summary>
        /// Draws the header for the Table of Contents page, including the title and background.
        /// </summary>
        private void DrawHeader()
        {
            FillBackground();

            var backup = Thread.CurrentThread.CurrentUICulture;
            Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo(_dataContext.Book.Language);

            _page.AxisY = _layout.MarginTop;
            double height = _styles.IntroConclusion.Height;

            _page.Graphic.DrawString(PdfMessages.TableOfContent, _styles.IntroConclusion, _styles.ColorTocTitle,
                new XRect(_page.AxisX, _page.AxisY, _page.Page.Width - _layout.MarginRight, height),
                XStringFormats.CenterLeft);
            _page.AxisY += height + 10;

            Thread.CurrentThread.CurrentUICulture = backup;

        }

        private void FillBackground()
        {
            _page.Graphic.DrawRoundedRectangle(null, _styles.ColorTocBackground, 0, 0, _page.Page.Width, _page.Page.Height, 0, 0);
        }

        public void DrawTableOfContents(List<Section> sections)
        {
            double availableWidth = _page.Page.Width - _layout.MarginLeft - _layout.MarginRight;
            int pageNoIndex = 0;

            // Add the legal notice item with the book language
            var backup = Thread.CurrentThread.CurrentUICulture;
            Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo(_dataContext.Book.Language);
            string legalTitle = PdfMessages.LegalNoticeTitle;
            Thread.CurrentThread.CurrentUICulture = backup;

            DrawSectionLine(availableWidth, pageNoIndex, legalTitle);


            // Add introduction, chapters and conclusion
            for (int secIdx = 0; secIdx < sections.Count; secIdx++)
            {
                var section = sections[secIdx];

                // If this is the FIRST or LAST section and it has only ONE chapter
                bool isFirstOrLast = (secIdx == 0 || secIdx == sections.Count - 1);
                if (isFirstOrLast && section.Chapters.Count == 1)
                {
                    pageNoIndex++;
                    DrawSectionLine(availableWidth, pageNoIndex, section.Title);
                    continue; // Skip to next section
                }

                // --- Normal Section Drawing ---
                CheckIfNewPage(_layout.LineHeight + 5);

                _page.Graphic.DrawString(section.Title, _styles.FontTocSection, _styles.ColorTocList,
                    new XRect(_layout.MarginLeft, _page.AxisY, availableWidth, _layout.LineHeight),
                    XStringFormats.TopLeft);
                _page.AxisY += _layout.LineHeight + 5;

                foreach (var chapter in section.Chapters)
                {
                    pageNoIndex++;
                    DrawChapterLine(availableWidth, pageNoIndex, chapter.Index.ToString(), chapter.Title);
                }

                if (section.Quiz?.Questions.Count > 0)
                {
                    // If the section has a quiz, add it to the TOC
                    CheckIfNewPage(_layout.LineHeight + 5);
                    pageNoIndex++;
                    DrawChapterLine(availableWidth, pageNoIndex, $"Q{_dataContext.Quiz[secIdx - 1].No}", PdfMessages.Quiz);
                }

                // Extra space after each section
                _page.AxisY += _layout.LineHeight * 0.5;
            }


            //pageNoIndex++;
            //DrawSectionLine(availableWidth, pageNoIndex, PdfMessages.Appendix);

            Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo(_dataContext.Book.Language);
            string termsHeader = PdfMessages.AppendixTerminologies;
            string quizHeader = PdfMessages.AppendixQuizAnswers;
            Thread.CurrentThread.CurrentUICulture = backup;

            // Add the terminology list with the book language
            if (_dataContext.Acronyms.Count > 0)
            {
                CheckIfNewPage(_layout.LineHeight + 5);
                pageNoIndex++;
                DrawSectionLine(availableWidth, pageNoIndex, termsHeader);
            }

            if (_dataContext.Quiz.Count > 0)
            {
                // If the section has a quiz, add it to the TOC
                CheckIfNewPage(_layout.LineHeight + 5);
                pageNoIndex++;
                DrawSectionLine(availableWidth, pageNoIndex, quizHeader);
            }
        }

        /// <summary>
        /// Draws a chapter line in the Table of Contents.
        /// </summary>
        private void DrawChapterLine(double availableWidth, int pageNoIndex, string index, string title)
        {
            CheckIfNewPage(_layout.LineHeight);

            double indentChapter = 20;
            int pageNo = _page.PageNumbers[pageNoIndex];

            string chapterIndex = $"{index}. ";
            string chapterTitle = title;
            string pageNoString = pageNo.ToString();

            double xStart = _layout.MarginLeft + indentChapter;

            double indexWidth = _page.Graphic.MeasureString(chapterIndex + " ", _styles.FontTocChapter).Width;
            double titleWidth = _page.Graphic.MeasureString(chapterTitle, _styles.FontTocChapter).Width;
            double pageNoWidth = _page.Graphic.MeasureString(pageNoString, _styles.FontTocChapter).Width;

            // Draw the index
            XRect rect1 = new XRect(xStart, _page.AxisY, indexWidth, _layout.LineHeight);
            _page.Graphic.DrawString(chapterIndex, _styles.FontTocChapter, _styles.ColorTocList, rect1, XStringFormats.TopLeft);
            AddTocLinkAnnotation(rect1, pageNo, _page.Page, _page.Graphic);
            xStart += indexWidth;

            // Draw the chapter title
            XRect rect2 = new XRect(xStart, _page.AxisY, titleWidth, _layout.LineHeight);
            _page.Graphic.DrawString(chapterTitle, _styles.FontTocChapter, _styles.ColorTocList, rect2, XStringFormats.TopLeft);
            AddTocLinkAnnotation(rect2, pageNo, _page.Page, _page.Graphic);
            xStart += titleWidth;

            // Dotted leader
            xStart += 5;
            double leaderEnd = _page.Page.Width - _layout.MarginRight - pageNoWidth;
            double leaderStart = xStart;
            double leaderWidth = leaderEnd - leaderStart - 3;

            if (leaderWidth > 0)
            {
                string leader = "";
                double dotWidth = _page.Graphic.MeasureString(".", _styles.FontTocChapter).Width;
                int dots = (int)(leaderWidth / dotWidth);

                if (dots > 0)
                    leader = new string('.', dots);

                XRect rect3 = new XRect(leaderStart, _page.AxisY, leaderWidth, _layout.LineHeight);
                _page.Graphic.DrawString(leader, _styles.FontTocChapter, _styles.ColorTocList, rect3, XStringFormats.TopLeft);
                AddTocLinkAnnotation(rect3, pageNo, _page.Page, _page.Graphic);
            }

            // Page number
            XRect rect4 = new XRect(_layout.MarginLeft + availableWidth - pageNoWidth, _page.AxisY, pageNoWidth, _layout.LineHeight);
            _page.Graphic.DrawString(pageNoString, _styles.FontTocChapter, _styles.ColorTocList, rect4, XStringFormats.TopLeft);
            AddTocLinkAnnotation(rect4, pageNo, _page.Page, _page.Graphic);

            _page.AxisY += _layout.LineHeight + 4;
        }

        /// <summary>
        /// Adds a section with a single chapter that does not have a chapter number.
        /// ie. Legal notice, introduction, conclusion.
        /// </summary>
        private int DrawSectionLine(double availableWidth, int pageNoIndex, string title)
        {
            CheckIfNewPage(_layout.LineHeight);

            int pageNo = _page.PageNumbers[pageNoIndex];
            string pageNoString = pageNo.ToString();

            // Alignment is SAME as chapter lines (respect indentChapter)
            double xStart = _layout.MarginLeft;

            double titleWidth = _page.Graphic.MeasureString(title, _styles.FontTocSection).Width;
            double pageNoWidth = _page.Graphic.MeasureString(pageNoString, _styles.FontTocSection).Width;


            // Draw the chapter title in section font
            double titleStart = xStart;
            XRect rect1 = new XRect(titleStart, _page.AxisY, titleWidth, _layout.LineHeight);
            _page.Graphic.DrawString(title, _styles.FontTocSection, _styles.ColorTocList, rect1, XStringFormats.TopLeft);
            AddTocLinkAnnotation(rect1, pageNo, _page.Page, _page.Graphic);

            // Dotted leader
            double dotWidth = _page.Graphic.MeasureString(".", _styles.FontTocSection).Width;
            double leaderStart = titleStart + titleWidth + 5;
            double leaderEnd = _layout.MarginLeft + availableWidth - pageNoWidth;
            double leaderWidth = leaderEnd - leaderStart + dotWidth - 5;

            if (leaderWidth > 0)
            {
                string leader = "";
                int dots = (int)(leaderWidth / dotWidth);

                if (dots > 0)
                    leader = new string('.', dots);

                XRect rect2 = new(leaderStart, _page.AxisY, leaderWidth, _layout.LineHeight);
                _page.Graphic.DrawString(leader, _styles.FontTocSection, _styles.ColorTocList, rect2, XStringFormats.TopLeft);
                AddTocLinkAnnotation(rect2, pageNo, _page.Page, _page.Graphic);
            }

            // Page number (still in section font)
            XRect rect3 = new XRect(_layout.MarginLeft + availableWidth - pageNoWidth, _page.AxisY, pageNoWidth, _layout.LineHeight);
            _page.Graphic.DrawString(pageNoString.ToString(), _styles.FontTocSection, _styles.ColorTocList, rect3, XStringFormats.TopLeft);
            AddTocLinkAnnotation(rect3, pageNo, _page.Page, _page.Graphic);

            _page.AxisY += _layout.LineHeight;
            _page.AxisY += _layout.LineHeight * 0.5; // Extra space after section

            return pageNoIndex;
        }

        private void CheckIfNewPage(double lineHeight)
        {
            int current = _currentPageIndex;

            _currentPageIndex = _page.CheckPageBreak(lineHeight, _currentPageIndex);

            // If a new page has been inserted, fill the background
            if (current != _currentPageIndex)
            {
                _pageScaling++;
                FillBackground();
            }
        }

        private void AddTocLinkAnnotation(XRect rect, int destinationPage, PdfPage page, XGraphics graphic)
        {
            _links.Add(new()
            {
                Rect = rect,
                DestinationPage = destinationPage,
                Page = page,
                Graphic = graphic

            });
        }

        private void ApplyPageLinks()
        {
            _links.ForEach(lnk =>
           {
               lnk.DestinationPage += BASE_PAGE_SCALING_BEFORE_TOC + _pageScaling;

               double pageHeight = lnk.Page.Height;
               double yBottom = pageHeight - lnk.Rect.Y - lnk.Rect.Height;

               var annotationRect = new PdfRectangle(
                   new XPoint(lnk.Rect.X, yBottom),
                   new XPoint(lnk.Rect.X + lnk.Rect.Width, yBottom + lnk.Rect.Height)
               );

               lnk.Page.AddDocumentLink(annotationRect, lnk.DestinationPage);
           });
        }
    }
}
