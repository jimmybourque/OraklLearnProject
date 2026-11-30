namespace JbtiEvolution.OraklLearn.Security.Middlewares;

/// <summary>
/// Safe, user-facing identifiers for OpenID Connect failures. Detailed Entra
/// responses stay in server logs and are never passed to the browser.
/// </summary>
public static class AuthenticationFailureCodes
{
    public const string InvalidClientSecret = "invalid-client-secret";
    public const string ExpiredClientSecret = "expired-client-secret";
    public const string RedirectUriMismatch = "redirect-uri-mismatch";
    public const string CorrelationFailed = "correlation-failed";
    public const string NonceFailed = "nonce-failed";
    public const string SignInFailed = "sign-in-failed";

    public static string FromException(Exception? exception)
    {
        var details = exception?.ToString();
        if (details?.Contains("AADSTS7000215", StringComparison.OrdinalIgnoreCase) == true)
            return InvalidClientSecret;
        if (details?.Contains("AADSTS7000222", StringComparison.OrdinalIgnoreCase) == true)
            return ExpiredClientSecret;
        if (details?.Contains("AADSTS50011", StringComparison.OrdinalIgnoreCase) == true)
            return RedirectUriMismatch;
        if (details?.Contains("Correlation failed", StringComparison.OrdinalIgnoreCase) == true)
            return CorrelationFailed;
        if (details?.Contains("nonce", StringComparison.OrdinalIgnoreCase) == true)
            return NonceFailed;

        return SignInFailed;
    }
}
