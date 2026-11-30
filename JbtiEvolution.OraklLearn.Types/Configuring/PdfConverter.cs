using System.Data.Common;

namespace JbtiEvolution.OraklLearn.Types.Configuring
{
    public class PdfConverterSettings
    {
        public PdfAppearanceSet[] Appearances { get; set; }
    }

    public class PdfAppearanceSet
    {
        public string Key { get; set; }
        public bool IsDefault { get; set; }
        public PdfStyleSettings Styles { get; set; }
        public PdfLayoutSettings Layout { get; set; }
        public string LogoUrl { get; set; }
    }

    public class PdfStyleSettings
    {
        public string ColorCoverTextRegular { get; set; }
        public string ColorCoverBackground { get; set; }
        public string ColorCoverLine { get; set; }
        public string ColorCoverMetaData { get; set; }
        public string ColorSummaryLine { get; set; }
        public string ColorSummaryTitle { get; set; }
        public string ColorTocTitle { get; set; }
        public string ColorTocList { get; set; }
        public string ColorTocBackground { get; set; }
        public string ColorSectionRibbon { get; set; }
        public string ColorSectionTitle { get; set; }
        public string ColorSectionBackground { get; set; }
        public string ColorChapterRibbon { get; set; }
        public string ColorChapterTitle1 { get; set; }
        public string ColorChapterTitle2 { get; set; }
        public string LogoText { get; set; }
        public double BaseFontSize { get; set; }

        public FontSettings FontTocSection { get; set; }
        public FontSettings FontTocChapter { get; set; }
        public FontSettings FontTag { get; set; }
        public FontSettings FontRegular { get; set; }
        public FontSettings FontCode { get; set; }
        public FontSettings FontCoverBookTitle { get; set; }
        public FontSettings FontCoverMetaData { get; set; }
        public FontSettings FontSection { get; set; }
        public FontSettings FontChapter { get; set; }
        public FontSettings FontChapterNo { get; set; }
        public FontSettings FontChapterSection { get; set; }
        public FontSettings FontFooterTitle { get; set; }
        public FontSettings FontFooterPageNo { get; set; }
        public FontSettings FontReference { get; set; }
        public FontSettings FontH1 { get; set; }
        public FontSettings FontH2 { get; set; }
        public FontSettings FontH3 { get; set; }
        public FontSettings FontH4 { get; set; }
        public FontSettings FontH5 { get; set; }
        public FontSettings FontH6 { get; set; }
        public FontSettings IntroConclusion { get; set; }
    }

    public class PdfLayoutSettings
    {
        public double MarginLeft { get; set; }
        public double MarginRight { get; set; }
        public double MarginBottom { get; set; }
        public double MarginTop { get; set; }
        public double BulletIndent { get; set; }
        public double NumberIndent { get; set; }
        public double Interline { get; set; }
        public double LineHeight { get; set; }
        public double CornerRadius1 { get; set; }
        public double CornerRadius2 { get; set; }
        public double BorderWidth { get; set; }
    }
}
