using System.Net;
using System.Net.Sockets;

namespace JbtiEvolution.OraklLearn.Security.Networking;

/// <summary>
/// Contains the security policy for remote raster-image retrieval.
/// </summary>
/// <remarks>
/// This class contains no HTTP transport or stream-reading code. The policy is
/// isolated so SSRF, response-size and content-format controls can be reviewed
/// and tested independently from the downloader.
/// </remarks>
public static class NetworkImageSecurity
{
    /// <summary>
    /// Maximum number of encoded bytes accepted for one image.
    /// </summary>
    /// <remarks>
    /// This limit protects memory and downstream image decoders from oversized
    /// or intentionally unbounded responses. It must be enforced while reading
    /// the stream because <c>Content-Length</c> may be absent or inaccurate.
    /// </remarks>
    /// <summary>
    /// Validates URL syntax, HTTPS/port policy and the initial DNS destination.
    /// </summary>
    /// <param name="url">Absolute URL supplied by application or user content.</param>
    /// <param name="cancellationToken">Cancels DNS resolution.</param>
    /// <returns>The normalized URI if it passes the security policy.</returns>
    /// <remarks>
    /// The method accepts only absolute HTTPS URLs on port 443 and rejects user
    /// information and fragments. The first DNS lookup is a preflight check; the
    /// connection layer must resolve again immediately before opening the socket.
    /// This method does not perform an HTTP request or follow redirects.
    /// </remarks>
    public static async ValueTask<Uri> ValidateUrlAsync(
        string url, CancellationToken cancellationToken = default)
    {
        Uri uri = ParseUri(url);
        await ResolvePublicAddressAsync(uri.Host, cancellationToken);
        return uri;
    }

    /// <summary>
    /// Resolves a host and returns a public address permitted for connection.
    /// </summary>
    /// <remarks>
    /// Rejects loopback, unspecified, private, link-local, multicast, unique-local,
    /// carrier-grade NAT, documentation and reserved ranges. It is called during
    /// preflight and again by the socket callback to reduce DNS-rebinding and
    /// time-of-check/time-of-use exposure.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// Thrown when no resolved address is publicly routable.
    /// </exception>
    public static async ValueTask<IPAddress> ResolvePublicAddressAsync(
        string host, CancellationToken cancellationToken = default)
    {
        IPAddress[] addresses = await Dns.GetHostAddressesAsync(host, cancellationToken);
        IPAddress? address = addresses.FirstOrDefault(IsPublicAddress);

        return address ?? throw new InvalidOperationException(
            "The image host does not resolve to a public address.");
    }

    /// <summary>Validates the optional response Content-Type metadata.</summary>
    /// <remarks>
    /// A missing type is allowed for compatibility with image servers that omit
    /// it. A supplied non-image type is rejected; magic bytes remain mandatory.
    /// </remarks>
    /// <exception cref="InvalidDataException">
    /// Thrown when the server declares a non-image media type.
    /// </exception>
    public static void ValidateContentType(string? mediaType)
    {
        if (mediaType != null && !mediaType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("The remote resource is not an image.");
    }

    /// <summary>Validates the declared and observed response size.</summary>
    /// <param name="contentLength">Optional Content-Length response header.</param>
    /// <param name="observedLength">Bytes already copied from the response stream.</param>
    /// <remarks>
    /// Callers should invoke this once with the response header and once per
    /// copied chunk with the cumulative byte count. This two-stage contract
    /// protects both fixed-length and chunked/streamed HTTP responses.
    /// </remarks>
    /// <exception cref="InvalidDataException">
    /// Thrown when either size exceeds the configured maximum image size.
    /// </exception>
    public static void ValidateContentLength(
        long? contentLength, long maxImageBytes, long observedLength = 0)
    {
        if (contentLength > maxImageBytes || observedLength > maxImageBytes)
            throw new InvalidDataException("The remote image exceeds the maximum allowed size.");
    }

    /// <summary>
    /// Validates magic bytes for a raster format supported by the renderers.
    /// </summary>
    /// <remarks>
    /// Content-Type is untrusted metadata; this check rejects HTML, XML/SVG and
    /// arbitrary binary content labelled as an image.
    /// </remarks>
    /// <exception cref="InvalidDataException">
    /// Thrown when the payload is too short or has no supported raster signature.
    /// </exception>
    public static void ValidateRasterImage(byte[] bytes)
    {
        if (bytes.Length < 12 || !IsSupportedRasterImage(bytes))
            throw new InvalidDataException("The remote resource is not a supported raster image.");
    }

    /// <summary>
    /// Parses and applies the non-DNS portion of the URL security policy.
    /// </summary>
    /// <remarks>
    /// Restricting the scheme and port prevents clear-text HTTP and unexpected
    /// service ports. Rejecting user information avoids ambiguous authority
    /// forms, while rejecting fragments avoids accepting client-side URL data
    /// that is not sent to the server and may hide review mistakes.
    /// </remarks>
    private static Uri ParseUri(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) ||
            !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ||
            uri.Port != 443 ||
            string.IsNullOrWhiteSpace(uri.Host) ||
            !string.IsNullOrEmpty(uri.UserInfo) ||
            !string.IsNullOrEmpty(uri.Fragment))
        {
            throw new InvalidOperationException("Only public HTTPS image URLs are allowed.");
        }

        return uri;
    }

    /// <summary>
    /// Classifies an IP address as safe for an external image destination.
    /// </summary>
    /// <remarks>
    /// IPv4-mapped IPv6 values are converted to IPv4 before classification. The
    /// IPv4 checks cover private, loopback, link-local, CGNAT, documentation,
    /// reserved and multicast ranges. The IPv6 checks cover link-local,
    /// site-local, multicast and unique-local ranges.
    /// </remarks>
    private static bool IsPublicAddress(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();

        if (IPAddress.IsLoopback(address) ||
            address.Equals(IPAddress.Any) ||
            address.Equals(IPAddress.IPv6Any) ||
            address.Equals(IPAddress.None))
            return false;

        byte[] bytes = address.GetAddressBytes();
        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            uint value = ((uint)bytes[0] << 24) | ((uint)bytes[1] << 16) |
                         ((uint)bytes[2] << 8) | bytes[3];

            return !IsInRange(value, 0x0A000000, 0x0AFFFFFF)       // 10/8
                && !IsInRange(value, 0x64400000, 0x647FFFFF)       // 100.64/10
                && !IsInRange(value, 0xAC100000, 0xAC1FFFFF)       // 172.16/12
                && !IsInRange(value, 0xC0000000, 0xC00000FF)       // 192.0.0/24
                && !IsInRange(value, 0xC0000200, 0xC00002FF)       // TEST-NET-1
                && !IsInRange(value, 0xC0A80000, 0xC0A8FFFF)       // 192.168/16
                && !IsInRange(value, 0xC6120000, 0xC613FFFF)       // TEST-NET-2
                && !IsInRange(value, 0xCB007100, 0xCB0071FF)       // TEST-NET-3
                && !IsInRange(value, 0xA9FE0000, 0xA9FEFFFF)       // 169.254/16
                && bytes[0] != 0
                && bytes[0] != 127
                && bytes[0] < 224;
        }

        return !address.IsIPv6LinkLocal &&
               !address.IsIPv6SiteLocal &&
               !address.IsIPv6Multicast &&
               (bytes[0] & 0xFE) != 0xFC;
    }

    /// <summary>
    /// Tests an IPv4 address represented as a big-endian integer against an
    /// inclusive network interval.
    /// </summary>
    /// <param name="value">IPv4 address encoded from most significant octet to least.</param>
    /// <param name="start">First address in the reserved interval.</param>
    /// <param name="end">Last address in the reserved interval.</param>
    private static bool IsInRange(uint value, uint start, uint end) =>
        value >= start && value <= end;

    /// <summary>
    /// Compares the payload prefix with known raster-image magic numbers.
    /// </summary>
    /// <remarks>
    /// The accepted signatures are PNG, JPEG, GIF, BMP and WebP. This is a
    /// lightweight type gate, not a complete image parser; the downstream
    /// renderer remains responsible for parsing dimensions and pixel data.
    /// </remarks>
    private static bool IsSupportedRasterImage(byte[] bytes) =>
        (bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47) ||
        (bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF) ||
        (bytes[0] == 0x47 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x38) ||
        (bytes[0] == 0x42 && bytes[1] == 0x4D) ||
        (bytes[0] == 0x52 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x46 &&
         bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50);
}
