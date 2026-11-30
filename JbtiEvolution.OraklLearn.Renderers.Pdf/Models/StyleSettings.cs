using JbtiEvolution.OraklLearn.Types.Configuring;
using PdfSharpCore.Drawing;

namespace JbtiEvolution.OraklLearn.Renderers.Pdf.Models
{
    public class StyleSettings
    {
        public StyleSettings()
        {

        }

        public StyleSettings(PdfStyleSettings styles)
        {
            ColorCoverTextRegular = styles.ColorCoverTextRegular.HexColorToXBrush();
            ColorCoverBackground = styles.ColorCoverBackground.HexColorToXBrush();
            ColorCoverLine = styles.ColorCoverLine.HexColorToXBrush();
            ColorCoverMetaData = styles.ColorCoverMetaData.HexColorToXBrush();
            ColorSummaryLine = styles.ColorSummaryLine.HexColorToXBrush();
            ColorSummaryTitle = styles.ColorSummaryTitle.HexColorToXBrush();
            ColorTocTitle = styles.ColorTocTitle.HexColorToXBrush();
            ColorTocList = styles.ColorTocList.HexColorToXBrush();
            ColorTocBackground = styles.ColorTocBackground.HexColorToXBrush();
            ColorSectionRibbon = styles.ColorSectionRibbon.HexColorToXBrush();
            ColorSectionTitle = styles.ColorSectionTitle.HexColorToXBrush();
            ColorSectionBackground = styles.ColorSectionBackground.HexColorToXBrush();
            ColorChapterRibbon = styles.ColorChapterRibbon.HexColorToXBrush();
            ColorChapterTitle1 = styles.ColorChapterTitle1.HexColorToXBrush();
            ColorChapterTitle2 = styles.ColorChapterTitle2.HexColorToXBrush();
            LogoText = styles.LogoText.HexColorToXBrush();

            BaseFontSize = styles.BaseFontSize;

            FontTocSection = styles.FontTocSection.ToXFont();
            FontTocChapter = styles.FontTocChapter.ToXFont();
            FontTag = styles.FontTag.ToXFont();
            FontRegular = styles.FontRegular.ToXFont();
            FontCode = styles.FontCode.ToXFont();
            FontCoverBookTitle = styles.FontCoverBookTitle.ToXFont();
            FontCoverMetaData = styles.FontCoverMetaData.ToXFont();
            FontSection = styles.FontSection.ToXFont();
            FontChapter = styles.FontChapter.ToXFont();
            FontChapterNo = styles.FontChapterNo.ToXFont();
            FontChapterSection = styles.FontChapterSection.ToXFont();
            FontFooterTitle = styles.FontFooterTitle.ToXFont();
            FontFooterPageNo = styles.FontFooterPageNo.ToXFont();
            FontReference = styles.FontReference.ToXFont();
            FontH1 = styles.FontH1.ToXFont();
            FontH2 = styles.FontH2.ToXFont();
            FontH3 = styles.FontH3.ToXFont();
            FontH4 = styles.FontH4.ToXFont();
            FontH5 = styles.FontH5.ToXFont();
            FontH6 = styles.FontH6.ToXFont();
            IntroConclusion = styles.IntroConclusion.ToXFont();
        }

        public XSolidBrush ColorCoverTextRegular { get; set; } = new(XColor.FromArgb(87, 93, 104));
        public XSolidBrush ColorCoverBackground { get; set; } = new(XColor.FromArgb(210, 216, 224));
        public XSolidBrush ColorCoverLine { get; set; } = new(XColor.FromArgb(87, 93, 104));
        public XSolidBrush ColorCoverMetaData { get; set; } = new(XColor.FromArgb(36, 45, 60));
        public XSolidBrush ColorSummaryLine { get; set; } = new(XColor.FromArgb(36, 45, 60));
        public XSolidBrush ColorSummaryTitle { get; set; } = new(XColor.FromArgb(36, 45, 60));
        public XSolidBrush ColorTocTitle { get; set; } = new(XColor.FromArgb(255, 255, 255));
        public XSolidBrush ColorTocList { get; set; } = new(XColor.FromArgb(210, 216, 224));
        public XSolidBrush ColorTocBackground { get; set; } = new(XColor.FromArgb(87, 93, 104));
        public XSolidBrush ColorSectionRibbon { get; set; } = new(XColor.FromArgb(87, 93, 104));
        public XSolidBrush ColorSectionTitle { get; set; } = new(XColor.FromArgb(210, 216, 224));
        public XSolidBrush ColorSectionBackground { get; set; } = new(XColor.FromArgb(210, 216, 224));
        public XSolidBrush ColorChapterRibbon { get; set; } = new(XColor.FromArgb(87, 93, 104));
        public XSolidBrush ColorChapterTitle1 { get; set; } = new(XColor.FromArgb(255, 255, 255));
        public XSolidBrush ColorChapterTitle2 { get; set; } = new(XColor.FromArgb(210, 216, 224));
        public XSolidBrush LogoText { get; set; } = new(XColor.FromArgb(87, 93, 104));
        public double BaseFontSize { get; set; } = 12.0;
        public XFont FontTocSection { get; set; } = new("Calibri", 12, XFontStyle.Bold);
        public XFont FontTocChapter { get; set; } = new("Calibri", 10, XFontStyle.Bold);
        public XFont FontTag { get; set; } = new("Calibri", 12, XFontStyle.Bold);
        public XFont FontRegular { get; set; } = new("Calibri", 12, XFontStyle.Regular);
        public XFont FontCode { get; set; } = new("Consolas", 9, XFontStyle.Regular);
        public XFont FontCoverBookTitle { get; set; } = new("Calibri", 32, XFontStyle.BoldItalic);
        public XFont FontCoverMetaData { get; set; } = new("Calibri", 9, XFontStyle.Bold);
        public XFont FontSection { get; set; } = new("Calibri", 20, XFontStyle.Bold);
        public XFont FontChapter { get; set; } = new("Calibri", 18, XFontStyle.Bold);
        public XFont FontChapterNo { get; set; } = new("Calibri", 26, XFontStyle.Bold);
        public XFont FontChapterSection { get; set; } = new("Calibri", 10, XFontStyle.Italic);
        public XFont FontFooterTitle { get; set; } = new("Calibri", 8, XFontStyle.Italic);
        public XFont FontFooterPageNo { get; set; } = new("Calibri", 12, XFontStyle.Italic);
        public XFont FontReference { get; set; } = new("Calibri", 9, XFontStyle.Italic);
        public XFont FontH1 { get; set; } = new("Calibri", 17, XFontStyle.Bold);
        public XFont FontH2 { get; set; } = new("Calibri", 14, XFontStyle.Bold);
        public XFont FontH3 { get; set; } = new("Calibri", 12, XFontStyle.Bold);
        public XFont FontH4 { get; set; } = new("Calibri", 11, XFontStyle.Bold);
        public XFont FontH5 { get; set; } = new("Calibri", 10, XFontStyle.Bold);
        public XFont FontH6 { get; set; } = new("Calibri", 9, XFontStyle.Bold);
        public XFont IntroConclusion { get; set; } = new("Calibri", 32, XFontStyle.Bold);
    }
}
