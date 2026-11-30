namespace OraklLearnCli.Azure;

/// <summary>
/// Identifies Docker errors that are emitted by the Windows Host Networking
/// Service (HNS). These failures are recoverable with one Docker Desktop
/// restart; unrelated Compose failures must never trigger that restart.
/// </summary>
internal static class DockerFailureClassifier
{
    public static bool IsDockerHubAccessDenied(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return false;
        }

        return message.Contains("requested access to the resource is denied", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("pull access denied", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("unauthorized: authentication required", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsHnsNetworkFailure(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return false;
        }

        return message.Contains("hnsCall", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("host networking service", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("hns error", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("hns", StringComparison.OrdinalIgnoreCase) &&
               (message.Contains("network", StringComparison.OrdinalIgnoreCase) ||
                message.Contains("object already exists", StringComparison.OrdinalIgnoreCase));
    }

    public static bool IsHnsNetworkConflict(string message) =>
        IsHnsNetworkFailure(message) &&
        (message.Contains("object already exists", StringComparison.OrdinalIgnoreCase) ||
         message.Contains("0x1392", StringComparison.OrdinalIgnoreCase));
}
