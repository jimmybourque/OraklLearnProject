using System.Text;

namespace OraklLearnCli.Azure;

internal sealed class InteractionLogger
{
    private const int MaximumLogFiles = 20;
    private readonly string _path;
    private readonly object _sync = new();

    private InteractionLogger(string path)
    {
        _path = path;
    }

    public string Path => _path;

    public static InteractionLogger Create(string outputDirectory)
    {
        Directory.CreateDirectory(outputDirectory);
        var timestamp = DateTime.Now.ToString("yyyyMMdd-HHmmssfff", System.Globalization.CultureInfo.InvariantCulture);
        var path = System.IO.Path.Combine(outputDirectory, $"ol-{timestamp}.log");
        var logger = new InteractionLogger(path);
        logger.Write("Session started.");
        CleanupOldLogs(outputDirectory, path);
        return logger;
    }

    public void Write(string message)
    {
        var line = $"[{DateTimeOffset.Now:O}] {message}{Environment.NewLine}";
        lock (_sync)
        {
            File.AppendAllText(_path, line, Encoding.UTF8);
        }
    }

    private static void CleanupOldLogs(string outputDirectory, string currentPath)
    {
        try
        {
            var logFiles = Directory.EnumerateFiles(outputDirectory, "ol-*.log")
                .OrderByDescending(path => File.GetLastWriteTimeUtc(path))
                .ThenByDescending(path => path, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            foreach (var oldPath in logFiles.Skip(MaximumLogFiles))
            {
                if (string.Equals(oldPath, currentPath, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                try
                {
                    File.Delete(oldPath);
                }
                catch (IOException)
                {
                    // Log rotation must not prevent provisioning when an old log is locked.
                }
                catch (UnauthorizedAccessException)
                {
                    // Log rotation must not prevent provisioning when an old log is protected.
                }
            }
        }
        catch (IOException)
        {
            // Log rotation is best effort and must not prevent provisioning.
        }
        catch (UnauthorizedAccessException)
        {
            // Log rotation is best effort and must not prevent provisioning.
        }
    }
}
