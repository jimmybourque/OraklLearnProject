namespace OraklLearnCli.Azure;

internal static class RepositoryRootLocator
{
    public static string Find(string startDirectory)
    {
        var executionDirectory = Path.GetFullPath(startDirectory);

        for (var current = new DirectoryInfo(executionDirectory); current is not null; current = current.Parent)
        {
            if (string.Equals(current.Name, "olcli", StringComparison.OrdinalIgnoreCase) &&
                current.Parent is not null)
            {
                return current.Parent.FullName;
            }

            if (Directory.Exists(Path.Combine(current.FullName, "olcli", "templates-containers-envs")) &&
                Directory.Exists(Path.Combine(current.FullName, "olcli", "templates-containers-envs-secrets")) &&
                File.Exists(Path.Combine(current.FullName, "JbtiEvolution.OraklLearn.sln")))
            {
                return current.FullName;
            }
        }

        return executionDirectory;
    }
}
