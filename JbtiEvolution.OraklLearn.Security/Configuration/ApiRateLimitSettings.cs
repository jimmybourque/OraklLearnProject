using System.ComponentModel.DataAnnotations;

namespace JbtiEvolution.OraklLearn.Security.Configuration;

public sealed class ApiRateLimitSettings
{
    public const string SectionName = "Security:ApiRateLimit";

    /// <summary>
    /// Maximum read requests permitted for one tenant or user during one replenishment period.
    /// </summary>
    [Range(1, 5 * 1024)]
    public int ReadRequestsPerMinute { get; set; }

    /// <summary>
    /// Maximum mutation requests permitted for one tenant or user during one replenishment period.
    /// </summary>
    [Range(1, 1024)]
    public int MutationRequestsPerMinute { get; set; }

    /// <summary>
    /// Maximum number of requests allowed to wait for a rate-limit token when the limiter is at capacity.
    /// This property has no explicit configured default; when it is omitted, the C# integer default is 0,
    /// so requests are rejected immediately instead of being queued.
    /// </summary>
    [Range(0, 32)]
    public int QueueLimit { get; set; }

    /// <summary>
    /// Interval, in seconds, after which the configured token budget is replenished.
    /// </summary>
    [Range(1, 3600)]
    public int ReplenishmentPeriodSeconds { get; set; }

    /// <summary>
    /// Retry-After response value, in seconds, returned when a request is rejected.
    /// </summary>
    [Range(1, 3600)]
    public int RetryAfterSeconds { get; set; }

    /// <summary>
    /// Optional directory containing the rate-limit buckets shared by all instances of this
    /// application. Leave this value empty for the in-memory limiter used during local Visual
    /// Studio development. In Docker, mount the same durable volume at this path in every replica.
    /// </summary>
    [Length(0,250)]
    public string? SharedStorageDirectory { get; set; }
}
