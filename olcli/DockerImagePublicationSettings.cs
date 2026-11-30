using System.Globalization;
using System.Text.RegularExpressions;

namespace OraklLearnCli.Azure;

internal sealed record DockerImagePublicationSettings(
    string ImagePrefix,
    string ImageTag,
    DockerReleaseChannel? ReleaseChannel,
    string? DockerHubOrganizationAccessToken = null);

internal enum DockerReleaseChannel
{
    Stable,
    Preview,
}

internal static partial class DockerImageTag
{
    public static bool IsThreePartVersion(string? value) =>
        !string.IsNullOrWhiteSpace(value) && ThreePartVersion().IsMatch(value);

    public static bool IsVersionWithOptionalReleaseChannel(string? value) =>
        !string.IsNullOrWhiteSpace(value) && VersionWithReleaseChannel().IsMatch(value);

    public static string? GetBaseVersion(string? value)
    {
        var match = VersionWithReleaseChannel().Match(value ?? string.Empty);
        return match.Success ? match.Groups[1].Value : null;
    }

    public static string IncrementPatchOrDefault(string? previousTag)
    {
        var baseVersion = GetBaseVersion(previousTag);
        if (baseVersion is null)
        {
            return "1.0.0";
        }

        var match = ThreePartVersion().Match(baseVersion);
        if (!match.Success || !int.TryParse(match.Groups[3].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var patch))
        {
            return "1.0.0";
        }

        return $"{match.Groups[1].Value}.{match.Groups[2].Value}.{checked(patch + 1).ToString(CultureInfo.InvariantCulture)}";
    }

    public static string ReplaceTag(string image, string tag)
    {
        var slashIndex = image.LastIndexOf('/');
        var tagSeparatorIndex = image.LastIndexOf(':');
        var imageName = tagSeparatorIndex > slashIndex ? image[..tagSeparatorIndex] : image;
        return $"{imageName}:{tag}";
    }

    [GeneratedRegex("^(\\d+)\\.(\\d+)\\.(\\d+)$", RegexOptions.CultureInvariant)]
    private static partial Regex ThreePartVersion();

    [GeneratedRegex("^(\\d+\\.\\d+\\.\\d+)(?:-(?:stable|preview))?$", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex VersionWithReleaseChannel();
}
