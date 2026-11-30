namespace JbtiEvolution.OraklLearn.Security.Configuration;

/// <summary>
/// Controls the response security headers shared by the exposed applications.
/// </summary>
public sealed class SecurityHeadersSettings
{
    public const string SectionName = "Security:Headers";

    /// <summary>
    /// Enables the security-header middleware. Set to false only for a controlled
    /// diagnostic scenario; production deployments should keep it enabled.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Redirects HTTP requests to HTTPS when the application is the TLS endpoint.
    /// Keep false when a reverse proxy terminates TLS unless forwarded-proto
    /// processing runs before this middleware.
    /// </summary>
    public bool EnforceHttps { get; set; } = false;

    /// <summary>
    /// Adds Strict-Transport-Security to HTTPS responses. HSTS tells browsers to
    /// use HTTPS for subsequent requests and helps prevent protocol downgrade attacks.
    /// </summary>
    public bool EnableHsts { get; set; } = true;

    /// <summary>
    /// Number of seconds for which the browser remembers the HSTS policy.
    /// 31536000 seconds equals one year.
    /// </summary>
    public int HstsMaxAgeSeconds { get; set; } = 31536000;

    /// <summary>
    /// Extends HSTS to all subdomains. Enable only when every subdomain supports HTTPS.
    /// </summary>
    public bool HstsIncludeSubDomains { get; set; } = true;

    /// <summary>
    /// Adds the HSTS preload directive. Without preload, a user's first request
    /// to 'http://example.com' can reach HTTP before the server redirects it to
    /// HTTPS. A browser that has the domain in its built-in preload list upgrades
    /// that request to HTTPS before sending anything, protecting the first visit.
    /// Setting this to true does not submit the domain automatically; it only
    /// declares eligibility. The domain must be submitted separately and should
    /// be enabled only when the domain and all HTTPS-required subdomains are
    /// permanently ready, because removal from browser preload lists can be slow.
    /// </summary>
    public bool HstsPreload { get; set; } = true;

    /// <summary>
    /// Content-Security-Policy value. The default policy is intentionally written
    /// as one header value with these directives:
    /// <list type="bullet">
    /// <item><description><c>default-src 'self'</c> allows unspecified resource
    /// types only from this application, limiting unexpected third-party loads.</description></item>
    /// <item><description><c>script-src 'self'</c> allows JavaScript only from
    /// this application origin. Inline script blocks and inline event attributes
    /// are blocked; handlers are wired from external JavaScript files.</description></item>
    /// <item><description><c>style-src 'self' 'unsafe-inline' https://cdnjs.cloudflare.com/ajax/libs/font-awesome/6.0.0-beta3/css/all.min.css</c>
    /// allows local styles, existing inline style attributes, and the Font Awesome
    /// stylesheet used by the UI. Remove the inline exception after migrating
    /// styles to stylesheets.</description></item>
    /// <item><description><c>img-src 'self' data: blob:</c> allows local images and
    /// the data/blob URLs generated for previews and uploaded images.</description></item>
    /// <item><description><c>font-src 'self' https://cdnjs.cloudflare.com/ajax/libs/font-awesome/6.0.0-beta3/webfonts/</c> allows
    /// local fonts and Font Awesome webfonts from the configured CDN.</description></item>
    /// <item><description><c>frame-ancestors 'none'</c> prevents other sites from
    /// embedding the application in an iframe, reducing clickjacking risk.</description></item>
    /// </list>
    /// </summary>
    public string ContentSecurityPolicy { get; set; } = "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline' https://cdnjs.cloudflare.com/ajax/libs/font-awesome/6.0.0-beta3/css/all.min.css; img-src 'self' data: blob:; font-src 'self' https://cdnjs.cloudflare.com/ajax/libs/font-awesome/6.0.0-beta3/webfonts/; frame-ancestors 'none';";

    /// <summary>
    /// Additional server origins allowed by <c>connect-src</c>. Configure
    /// localhost values for local development or the public FQDN for an
    /// internet-facing deployment. The application origin remains covered by
    /// <c>'self'</c>.
    /// </summary>
    public string[] AllowedServerOrigins { get; set; } = [];

    /// <summary>
    /// Blob Storage origins allowed by <c>img-src</c>, for example
    /// <c>https://orakllearn.blob.core.windows.net</c>.
    /// </summary>
    public string[] AllowedBlobOrigins { get; set; } = [];

    /// <summary>
    /// Controls which referrer information the browser sends with outgoing requests.
    /// Examples include 'no-referrer' (send nothing), 'same-origin' (send the full
    /// URL only to the same origin), 'origin' (send only the scheme, host and port),
    /// and 'strict-origin-when-cross-origin' (send the full URL same-origin, but
    /// only the origin cross-origin and nothing when downgrading from HTTPS).
    /// 'no-referrer' provides the strongest privacy because it never discloses
    /// the referring URL. 'same-origin' is appropriate when internal referrer
    /// information is needed, provided URLs do not contain sensitive paths or
    /// query-string values. The default 'no-referrer' prevents URL paths and
    /// query strings from leaking to other sites or internal components.
    /// </summary>
    public string ReferrerPolicy { get; set; } = "no-referrer";

    /// <summary>
    /// Controls which browser capabilities pages and embedded frames may use.
    /// An empty allowlist disables a feature completely: 'camera=()' disables
    /// camera access, 'microphone=()' disables microphone access, and
    /// 'geolocation=()' disables location access. To allow a feature only for
    /// this application, use an allowlist such as 'camera=(self)'; to allow a
    /// specific external origin, use for example
    /// 'geolocation=(self "https://maps.example.com")'. Avoid '*' unless every
    /// origin should be allowed. This policy is an additional restriction and
    /// does not replace HTTPS, authentication, or the browser's user permission
    /// prompt.
    /// </summary>
    public string PermissionsPolicy { get; set; } = "camera=(), microphone=(self), geolocation=()";
}
