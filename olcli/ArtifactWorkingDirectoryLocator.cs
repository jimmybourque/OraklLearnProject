namespace OraklLearnCli.Azure;

/// <summary>
/// Locates the directory that owns generated configuration artifacts.
/// A configuration directory in a parent takes precedence so that <c>ol</c>
/// can be launched from any child directory of an existing installation.
/// </summary>
internal static class ArtifactWorkingDirectoryLocator
{
    public static string Find(string executionDirectory)
    {
        var fullExecutionDirectory = Path.GetFullPath(executionDirectory);

        for (var current = new DirectoryInfo(fullExecutionDirectory); current is not null; current = current.Parent)
        {
            if (Directory.Exists(Path.Combine(current.FullName, ArtifactDirectory.RootDirectoryName)))
            {
                return current.FullName;
            }
        }

        return fullExecutionDirectory;
    }
}
