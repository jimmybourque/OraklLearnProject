using PdfSharpCore.Drawing;

namespace JbtiEvolution.OraklLearn.Renderers.Pdf.Models
{
    internal class Chunk
    {
        public string Text { get; set; } = "";
        public required XFont Font { get; set; }
        public XBrush? Brush { get; set; }
        public bool IsCode { get; set; }
        public string? LinkUrl { get; set; } = "";
        public bool IsImage { get; set; }
        public string ImageUrl { get; set; } = "";
        public string ImageAlt { get; set; } = "";
    }
}
