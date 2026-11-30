using OraklLearnCli.Azure;
using Xunit;

namespace OraklLearnCli.Azure.Tests;

public sealed class ArtifactWorkingDirectoryLocatorTests : IDisposable
{
    private readonly string _temporaryDirectory = Path.Combine(Path.GetTempPath(), $"olcli-tests-{Guid.NewGuid():N}");

    [Fact]
    public void Finds_nearest_parent_that_contains_generated_configuration()
    {
        var configurationRoot = Path.Combine(_temporaryDirectory, "installation");
        var executionDirectory = Path.Combine(configurationRoot, "tools", "nested");
        Directory.CreateDirectory(Path.Combine(configurationRoot, ArtifactDirectory.RootDirectoryName));
        Directory.CreateDirectory(executionDirectory);

        var result = ArtifactWorkingDirectoryLocator.Find(executionDirectory);

        Assert.Equal(Path.GetFullPath(configurationRoot), result);
    }

    [Fact]
    public void Uses_execution_directory_when_no_parent_contains_generated_configuration()
    {
        var executionDirectory = Path.Combine(_temporaryDirectory, "tools", "nested");
        Directory.CreateDirectory(executionDirectory);

        var result = ArtifactWorkingDirectoryLocator.Find(executionDirectory);

        Assert.Equal(Path.GetFullPath(executionDirectory), result);
    }

    public void Dispose()
    {
        if (Directory.Exists(_temporaryDirectory))
        {
            Directory.Delete(_temporaryDirectory, recursive: true);
        }
    }
}
