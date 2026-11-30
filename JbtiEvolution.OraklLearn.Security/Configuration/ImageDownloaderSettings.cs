using System.ComponentModel.DataAnnotations;

namespace JbtiEvolution.OraklLearn.Security.Configuration;

public sealed class ImageDownloaderSettings
{
    public static string SectionName => "Security:ImageDownloader";

    /// <summary>
    /// Maximum number of bytes accepted for one downloaded raster image.
    /// </summary>
    [Range(1, 1024 * 1024 * 1024)]
    public long MaxImageBytes { get; set; }
}
