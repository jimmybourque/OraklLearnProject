namespace JbtiEvolution.OraklLearn.Security.Configuration;

/// <summary>
/// Locations used to keep authentication data after an application restart.
///
/// This model only reads configuration; it does not share data by itself. When
/// the application runs with multiple instances, both locations must point to
/// storage that is persistent and accessible by every instance that belongs to
/// the same application. In a load-balanced deployment, the storage must be
/// reachable from every server or node hosting an instance, so all instances
/// read and write the same key and token data. A local disk or a separate
/// Docker volume per replica does not provide this sharing.
///
/// Sharing this storage does not share user sessions between API and AdminAPI.
/// Each application deliberately has its own authentication cookie, such as
/// <c>OraklLearn.API</c> and <c>OraklLearn.Admin</c>. Logging out of one application
/// therefore does not clear the other application's cookie. If both applications
/// use the same Entra ID client, the Entra single-sign-on session may authenticate
/// the user silently again in the other application.
/// </summary>
public sealed class AuthenticationStorageOptions
{
    public const string SectionName = "Security:AuthenticationStorage";

    /// <summary>
    /// Directory containing the ASP.NET Core Data Protection keys used to protect
    /// authentication cookies. Losing these keys signs users out. Replicas of
    /// the same application must mount the same directory, and must use the
    /// same Data Protection application name, so that every instance can decrypt
    /// cookies issued by another instance. API and AdminAPI intentionally use
    /// different application names and therefore do not share cookies. This
    /// directory contains encryption keys, not active login sessions. Every
    /// server or cluster node running another replica of the same application
    /// must be able to access this exact directory and key set.
    /// </summary>
    public string? AuthenticationCookiesDirectory { get; set; }

    /// <summary>
    /// Directory containing MSAL tokens used to call downstream APIs. Losing this
    /// cache requires tokens to be acquired again, but does not replace cookie keys.
    /// With multiple replicas, this directory must be a shared filesystem; a
    /// separate local disk or Docker volume per replica creates separate caches.
    /// For larger deployments, use a distributed cache such as Redis or SQL
    /// instead of relying on a file cache. The selected storage must be
    /// reachable from every server or cluster node so all instances read the
    /// same MSAL token entries.
    /// </summary>
    public string? MSALTokenCacheDirectory { get; set; }

    public void Validate()
    {
        ValidateRequired(AuthenticationCookiesDirectory, nameof(AuthenticationCookiesDirectory));
        ValidateRequired(MSALTokenCacheDirectory, nameof(MSALTokenCacheDirectory));
    }

    private static void ValidateRequired(string? value, string propertyName)
    {
        if (string.IsNullOrWhiteSpace(value) ||
            string.Equals(value, "__override__value__", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Required configuration '{SectionName}:{propertyName}' is missing or contains the placeholder '__override__value__'.");
        }
    }
}
