using OraklLearnCli.Azure;
using Xunit;

namespace OraklLearnCli.Azure.Tests;

public sealed class DockerFailureClassifierTests
{
    [Theory]
    [InlineData("failed to create network test1_workers: failed during hnsCallRawResponse: hnsCall failed in Win32: The object already exists. (0x1392)")]
    [InlineData("Error response from daemon: HNS network creation failed")]
    [InlineData("The Windows Host Networking Service could not create the network")]
    public void Identifies_recoverable_hns_network_failures(string message)
    {
        Assert.True(DockerFailureClassifier.IsHnsNetworkFailure(message));
    }

    [Theory]
    [InlineData("failed to create network test1_workers: failed during hnsCallRawResponse: hnsCall failed in Win32: The object already exists. (0x1392)")]
    [InlineData("HNS error: object already exists")]
    public void Identifies_stale_hns_network_conflicts(string message)
    {
        Assert.True(DockerFailureClassifier.IsHnsNetworkConflict(message));
    }

    [Theory]
    [InlineData("failed to pull image: unauthorized")]
    [InlineData("bind: Only one usage of each socket address is normally permitted")]
    [InlineData("failed to create network: invalid subnet")]
    public void Does_not_restart_docker_for_unrelated_compose_errors(string message)
    {
        Assert.False(DockerFailureClassifier.IsHnsNetworkFailure(message));
        Assert.False(DockerFailureClassifier.IsHnsNetworkConflict(message));
    }
}
