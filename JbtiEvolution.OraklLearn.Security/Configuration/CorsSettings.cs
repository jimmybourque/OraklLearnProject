namespace JbtiEvolution.OraklLearn.Security.Configuration;

/// <summary>
/// Controls the browser origins that may call an application API.
/// </summary>
public sealed class CorsSettings
{
    public const string SectionName = "Security:Cors";

    /// <summary>
    /// Exact origins, including scheme and host, allowed to make browser requests.
    /// Do not include paths or trailing slashes.
    /// </summary>
    /// <summary>
    /// Exact browser origins allowed to call the API. Each value must include
    /// the scheme and host, for example 'https://portal.example.com' or
    /// 'https://localhost:31443'. Do not include a path, query string, or
    /// wildcard. Keeping this list explicit prevents arbitrary websites from
    /// reading API responses.
    /// </summary>
    public string[] AllowedOrigins { get; set; } = [];

    /// <summary>
    /// HTTP methods that an allowed origin may use. Keep this list limited to
    /// methods actually required by the browser clients; OPTIONS is needed for
    /// CORS preflight requests.
    /// </summary>
    public string[] AllowedMethods { get; set; } = ["GET", "POST", "PUT", "DELETE", "OPTIONS"];

    /// <summary>
    /// Non-simple request headers that an allowed origin may send. Include only
    /// headers used by the clients, such as Authorization and Content-Type.
    /// </summary>
    public string[] AllowedHeaders { get; set; } = ["Authorization", "Content-Type", "If-Match", "Language"];

    /// <summary>
    /// Allows browsers to send credentials such as cookies with cross-origin
    /// requests. Keep false when clients use bearer tokens in the Authorization
    /// header. Enable only when cross-origin cookies are required and explicit
    /// origins, Secure/SameSite cookie settings, and CSRF protection are in place.
    /// </summary>
    public bool AllowCredentials { get; set; }
}
