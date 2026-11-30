namespace OraklLearnCli.Azure;

internal static class TemplateDirectoryLocator
{
    public static string Get(string baseDirectory, string templateDirectoryName)
    {
        var publishedDirectory = Path.Combine(baseDirectory, templateDirectoryName);
        if (Directory.Exists(publishedDirectory))
        {
            return publishedDirectory;
        }

        return Path.Combine(baseDirectory, "olcli", templateDirectoryName);
    }
}
