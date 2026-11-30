using JbtiEvolution.OraklLearn.Types.Configuring;

namespace JbtiEvolution.OraklLearn.Renderers.Pdf.Models
{
    public class LayoutSettings
    {
        public LayoutSettings(StyleSettings styles)
        {
            LineHeight = styles.BaseFontSize * Interline;
        }

        public LayoutSettings(StyleSettings styles, PdfLayoutSettings layout)
        {
            LineHeight = styles.BaseFontSize * Interline;

            MarginLeft = layout.MarginLeft;
            MarginRight = layout.MarginRight;
            MarginBottom = layout.MarginBottom;
            MarginTop = layout.MarginTop;
            BulletIndent = layout.BulletIndent;
            NumberIndent = layout.NumberIndent;
            Interline = layout.Interline;
            LineHeight = layout.LineHeight;
            CornerRadius1 = layout.CornerRadius1;
            CornerRadius2 = layout.CornerRadius2;
            BorderWidth = layout.BorderWidth;
        }

        public double MarginLeft { get; set; } = 30;
        public double MarginRight { get; set; } = 30;
        public double MarginBottom { get; set; } = 50;
        public double MarginTop { get; set; } = 40;
        public double BulletIndent { get; set; } = 15;
        public double NumberIndent { get; set; } = 23;
        public double Interline { get; set; } = 1.2;
        public double LineHeight { get; set; } = 12;
        public double CornerRadius1 { get; set; } = 4;
        public double CornerRadius2 { get; set; } = 2;
        public double BorderWidth { get; set; } = 0.1;
    }
}
