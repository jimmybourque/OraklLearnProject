using PdfSharpCore.Drawing;
using JbtiEvolution.OraklLearn.Security.Networking;

namespace JbtiEvolution.OraklLearn.Renderers.Pdf
{
    internal static class GraphicHelper
    {
        public static XImage LoadImageFromUrl(this string urlOrPath)
        {
            if (Uri.TryCreate(urlOrPath, UriKind.Absolute, out Uri? uri) &&
                string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            {
                byte[] bytes = ImageDownloader.Download(urlOrPath);

                return XImage.FromStream(() => new MemoryStream(bytes));
            }
            else
                throw new Exception(PdfMessages.InvalidUrl);
        }

        public static bool TryGetValue(this string[] values, string key, out string? data)
        {
            foreach (var value in values)
            {
                string prefix = key + "=";
                string[] keyPairs = value.Split('\n');

                foreach (string keyPair in keyPairs)
                {
                    if (keyPair.StartsWith(prefix))
                    {
                        data = keyPair[prefix.Length..].Trim();
                        return true;
                    }
                }
            }

            data = null;
            return false;
        }

        public static void PrepareImage(this XImage image, float maxSize, out float? drawW, out float? drawH)
        {
            float iw = image.PixelWidth;
            float ih = image.PixelHeight;

            int desiredDPI = 125;
            float naturalW = iw / desiredDPI * 72;
            float naturalH = ih / desiredDPI * 72;

            // Now cap by maxImageWidth/Height if needed:
            float scaleW = maxSize / naturalW;
            float scaleH = maxSize / naturalH;
            float scale = Math.Min(1.0f, Math.Min(scaleW, scaleH));

            drawW = naturalW * scale;
            drawH = naturalH * scale;
        }
    }
}
