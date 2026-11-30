using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace JbtiEvolution.OraklLearn.Generator
{
    [SuppressMessage("Interoperability", "CA1416:Validate platform compatibility",
        Justification = "You should not use old operating systems")]
    public class ImageResizerHelper
    {
        public static async Task<byte[]> DownloadAndResize(string base64, float ratio)
        {
            Image originalImage = ConvertToImageAsync(base64);

            if (originalImage == null)
                return null;

            Image resizedImage = ResizeImage(originalImage, ratio);
            return ImageToBytes(resizedImage, ImageFormat.Jpeg);
        }

        /// <summary>
        /// Convert the base64 string to an image. 
        /// The base64 string is expected to be in the format "data:image/jpeg;base64,/9j/4AAQSkZJRgABAQAAAQABAAD...".
        /// </summary>
        private static Image ConvertToImageAsync(string base64)
        {
            try
            {
                byte[] imageBytes = Convert.FromBase64String(base64);

                using MemoryStream ms = new(imageBytes);
                return Image.FromStream(ms);
            }
            catch (Exception ex)
            {
                Console.WriteLine(string.Format(SystemCodesMessages.ConvertingImageException, ex.Message));
                throw;
            }
        }

        /// <summary>
        /// Resize the image to the desired dimensions.
        /// </summary>
        private static Image ResizeImage(Image originalImage, float scale)
        {
            int newWidth = (int)(originalImage.Width * scale);
            int newHeight = (int)(originalImage.Height * scale);
            Bitmap resizedImage = new(newWidth, newHeight);

            using (Graphics graphics = Graphics.FromImage(resizedImage))
            {
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.DrawImage(originalImage, 0, 0, newWidth, newHeight);
            }

            return resizedImage;
        }

        /// <summary>
        /// Convert the image to binary as an array of bytes.
        /// </summary>
        private static byte[] ImageToBytes(Image image, ImageFormat format)
        {
            using MemoryStream ms = new();

            image.Save(ms, format);
            return ms.ToArray();
        }
    }
}
