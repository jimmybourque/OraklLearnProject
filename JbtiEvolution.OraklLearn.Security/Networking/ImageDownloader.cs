using System.Net;
using System.Net.Sockets;
using JbtiEvolution.OraklLearn.Security.Configuration;

namespace JbtiEvolution.OraklLearn.Security.Networking;

/// <summary>
/// Downloads raster images using the policy defined by
/// <see cref="NetworkImageSecurity"/>.
/// </summary>
/// <remarks>
/// This class owns HTTP transport and bounded stream copying only. URL, DNS/IP,
/// response metadata and image-format policy remain in this Security project.
/// </remarks>
public static class ImageDownloader
{
    private static readonly HttpClient Client = CreateClient();
    private static ImageDownloaderSettings Settings { get; set; } = new();

    /// <summary>Applies the configured security limits used by the downloader.</summary>
    public static void Configure(ImageDownloaderSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        Settings = settings;
    }

    /// <summary>Downloads an image asynchronously without blocking the caller.</summary>
    /// <param name="url">Absolute HTTPS URL of the remote raster image.</param>
    /// <param name="cancellationToken">Cancels validation, connection and reading.</param>
    /// <returns>Validated image bytes.</returns>
    public static Task<byte[]> DownloadAsync(string url, CancellationToken cancellationToken = default) =>
        DownloadAsyncCore(url, cancellationToken);

    /// <summary>
    /// Synchronous adapter for APIs such as the PDF renderer that cannot await.
    /// </summary>
    /// <remarks>
    /// This method blocks the calling thread. Asynchronous workers should use
    /// <see cref="DownloadAsync"/>.
    /// </remarks>
    public static byte[] Download(string url) =>
        DownloadAsyncCore(url, CancellationToken.None).GetAwaiter().GetResult();

    /// <summary>Performs validated transport and bounded stream copying.</summary>
    private static async Task<byte[]> DownloadAsyncCore(
        string url, CancellationToken cancellationToken)
    {
        Uri uri = await NetworkImageSecurity.ValidateUrlAsync(url, cancellationToken);

        using HttpResponseMessage response = await Client.GetAsync(
            uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        NetworkImageSecurity.ValidateContentLength(
            response.Content.Headers.ContentLength, Settings.MaxImageBytes);
        NetworkImageSecurity.ValidateContentType(response.Content.Headers.ContentType?.MediaType);

        await using Stream responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using MemoryStream image = new();
        byte[] buffer = new byte[81920];

        int read;
        while ((read = await responseStream.ReadAsync(buffer.AsMemory(), cancellationToken)) > 0)
        {
            NetworkImageSecurity.ValidateContentLength(null, Settings.MaxImageBytes, image.Length + read);
            await image.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }

        byte[] bytes = image.ToArray();
        NetworkImageSecurity.ValidateRasterImage(bytes);
        return bytes;
    }

    /// <summary>
    /// Creates the shared HTTP transport with redirects and unbounded waits disabled.
    /// </summary>
    private static HttpClient CreateClient()
    {
        SocketsHttpHandler handler = new()
        {
            AllowAutoRedirect = false,
            ConnectTimeout = TimeSpan.FromSeconds(5),
            ConnectCallback = ConnectToValidatedAddressAsync
        };

        return new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(15)
        };
    }

    /// <summary>
    /// Resolves and connects to an address approved immediately before opening
    /// the socket, reducing DNS-rebinding exposure.
    /// </summary>
    private static async ValueTask<Stream> ConnectToValidatedAddressAsync(
        SocketsHttpConnectionContext context, CancellationToken cancellationToken)
    {
        IPAddress address = await NetworkImageSecurity.ResolvePublicAddressAsync(
            context.DnsEndPoint.Host, cancellationToken);

        TcpClient client = new(address.AddressFamily);
        await client.ConnectAsync(address, context.DnsEndPoint.Port, cancellationToken);

        return new NetworkStream(client.Client, ownsSocket: true);
    }
}
