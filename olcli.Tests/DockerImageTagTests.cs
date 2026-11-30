using OraklLearnCli.Azure;
using Xunit;

namespace OraklLearnCli.Azure.Tests;

public sealed class DockerImageTagTests
{
    [Theory]
    [InlineData(null, "1.0.0")]
    [InlineData("1.0.0", "1.0.1")]
    [InlineData("1.7.34", "1.7.35")]
    [InlineData("1.7.34-preview", "1.7.35")]
    [InlineData("1.7.34-stable", "1.7.35")]
    public void IncrementPatchOrDefault_proposes_the_expected_tag(string? previousTag, string expectedTag)
    {
        Assert.Equal(expectedTag, DockerImageTag.IncrementPatchOrDefault(previousTag));
    }

    [Fact]
    public void ReplaceTag_keeps_the_repository_and_updates_only_the_tag()
    {
        Assert.Equal(
            "jbtievolution/orakllearn.api:latest",
            DockerImageTag.ReplaceTag("jbtievolution/orakllearn.api:1.0.1", "latest"));
    }

    [Theory]
    [InlineData("1.0.0", true)]
    [InlineData("1.4.12", true)]
    [InlineData("latest", false)]
    [InlineData("1.0", false)]
    public void IsThreePartVersion_accepts_only_buildable_image_versions(string value, bool expected)
    {
        Assert.Equal(expected, DockerImageTag.IsThreePartVersion(value));
    }

    [Theory]
    [InlineData("1.0.0", true)]
    [InlineData("1.0.14-preview", true)]
    [InlineData("1.0.14-stable", true)]
    [InlineData("latest-preview", false)]
    [InlineData("1.0.14-dev", false)]
    public void IsVersionWithOptionalReleaseChannel_accepts_release_channel_tags(string value, bool expected)
    {
        Assert.Equal(expected, DockerImageTag.IsVersionWithOptionalReleaseChannel(value));
    }
}
