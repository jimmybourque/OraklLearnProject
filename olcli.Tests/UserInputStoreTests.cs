using OraklLearnCli.Azure;
using Xunit;

namespace OraklLearnCli.Azure.Tests;

public sealed class UserInputStoreTests : IDisposable
{
    private readonly string _temporaryDirectory = Path.Combine(Path.GetTempPath(), $"olcli-tests-{Guid.NewGuid():N}");

    [Fact]
    public void Finds_artifact_subdirectories_that_contain_artifact_inputs()
    {
        var artifactsRoot = Path.Combine(_temporaryDirectory, ArtifactDirectory.RootDirectoryName);
        var onlineDirectory = Path.Combine(artifactsRoot, "online");
        Directory.CreateDirectory(onlineDirectory);
        Directory.CreateDirectory(Path.Combine(artifactsRoot, "localhost"));
        File.WriteAllText(Path.Combine(onlineDirectory, ".artifacts-inputs.json"), "{}");

        var result = UserInputStore.FindOutputSubdirectories(_temporaryDirectory);

        Assert.Equal(["online"], result);
        Assert.Equal("online", UserInputStore.FindSingleOutputSubdirectory(_temporaryDirectory));
    }

    public void Dispose()
    {
        if (Directory.Exists(_temporaryDirectory))
        {
            Directory.Delete(_temporaryDirectory, recursive: true);
        }
    }
}
