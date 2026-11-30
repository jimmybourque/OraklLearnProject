using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;

namespace JbtiEvolution.OraklLearn.Renderers.Pdf
{
    internal interface IPage
    {
        PdfPage Page { get; }
        int PageIndex { get; }
        public XGraphics Graphic { get; }
        PdfDocument Pdf { get; }
        double AxisX { get; set; }
        double AxisY { get; set; }
        public int TocEnabledAt { get; } // Page index where to insert the TOC
        List<int> PageNumbers { get; }

        int NewPage(bool addFooter = true, bool addIndex = false, int? insertAt = null);
        void AddFooter();
        int CheckPageBreak(double addHeight = -1, int? currentPageIndex = null);
        bool PreCheckPageBreak(double addHeight = -1);
    }
}
