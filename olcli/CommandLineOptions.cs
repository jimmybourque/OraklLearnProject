namespace OraklLearnCli.Azure;

internal sealed record CommandLineOptions(bool Silent, string? OutputSubdirectory, bool ShowHelp = false)
{
    public static CommandLineOptions Parse(string[] args)
    {
        var silent = false;
        string? outputSubdirectory = null;

        for (var index = 0; index < args.Length; index++)
        {
            var argument = args[index];
            if (string.Equals(argument, "-h", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(argument, "--help", StringComparison.OrdinalIgnoreCase))
            {
                return new CommandLineOptions(false, null, ShowHelp: true);
            }

            if (string.Equals(argument, "-silent", StringComparison.OrdinalIgnoreCase))
            {
                silent = true;
                continue;
            }

            if (string.Equals(argument, "-artifacts", StringComparison.OrdinalIgnoreCase))
            {
                if (index + 1 >= args.Length || args[index + 1].StartsWith("-", StringComparison.Ordinal))
                {
                    throw new ArgumentException("The -artifacts <folder> option requires a folder name.");
                }

                outputSubdirectory = args[++index];
                continue;
            }

            if (argument.StartsWith("-artifacts=", StringComparison.OrdinalIgnoreCase))
            {
                var separatorIndex = argument.IndexOf('=');
                outputSubdirectory = argument[(separatorIndex + 1)..];
                if (string.IsNullOrWhiteSpace(outputSubdirectory))
                {
                    throw new ArgumentException("The -artifacts <folder> option requires a folder name.");
                }

                continue;
            }

            throw new ArgumentException($"Unknown option: {argument}");
        }

        if (silent && string.IsNullOrWhiteSpace(outputSubdirectory))
        {
            throw new ArgumentException("The -artifacts <folder> option is required when -silent is used.");
        }

        return new CommandLineOptions(silent, outputSubdirectory);
    }

    public static void WriteHelp(TextWriter writer)
    {
        writer.WriteLine("OraklLearn Azure provisioning");
        writer.WriteLine();
        writer.WriteLine("Usage:");
        writer.WriteLine("  ol [-silent] [-artifacts <folder>]");
        writer.WriteLine();
        writer.WriteLine("Options:");
        writer.WriteLine("  -silent                 Use saved or computed defaults when available.");
        writer.WriteLine("  -artifacts <folder>     Artifacts subdirectory. Required with -silent.");
        writer.WriteLine("  -artifacts=<folder>     Equivalent form of -artifacts <folder>.");
        writer.WriteLine("  -h, --help              Display this help message.");
    }
}
