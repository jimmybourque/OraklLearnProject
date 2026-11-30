using JbtiEvolution.OraklLearn.Types.Configuring;
using PdfSharpCore.Drawing;

namespace JbtiEvolution.OraklLearn.Renderers.Pdf
{
    public static class MiscHelper
    {
        public static XFont ToXFont(this FontSettings settings)
        {
            if (!Enum.TryParse(settings.Style, out XFontStyle style))
                throw new ArgumentException($"Invalid font style: {settings.Style}");

            try
            {
                return new XFont(settings.FamilyName, (double)settings.EmSize, style);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Failed to create font '{settings.FamilyName}' with size {settings.EmSize} and style {settings.Style}", ex);
            }
        }

        public static XSolidBrush HexColorToXBrush(this string hex)
        {
            // Remove the '#' if it's there
            if (hex.StartsWith("#"))
                hex = hex.Substring(1);

            if (hex.Length != 6)
                throw new ArgumentException("Hex color must be 6 digits.", nameof(hex));

            int r = Convert.ToInt32(hex.Substring(0, 2), 16);
            int g = Convert.ToInt32(hex.Substring(2, 2), 16);
            int b = Convert.ToInt32(hex.Substring(4, 2), 16);

            return new XSolidBrush(XColor.FromArgb(r, g, b));
        }
    }
}
