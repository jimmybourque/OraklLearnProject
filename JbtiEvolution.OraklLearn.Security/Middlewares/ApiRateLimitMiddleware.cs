using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using JbtiEvolution.OraklLearn.Security.Configuration;
using JbtiEvolution.OraklLearn.Types.Configuring;

namespace JbtiEvolution.OraklLearn.Security.Middlewares;

/// <summary>
/// Applies the shared per-tenant/user request budget to an application pipeline.
/// </summary>
public sealed class ApiRateLimitMiddleware(
    RequestDelegate next,
    IApiRequestRateLimiter limiter,
    IOptions<ApiRateLimitSettings> settings)
{
    public async Task InvokeAsync(HttpContext context)
    {
        bool isAcquired = await limiter.TryAcquireAsync(context, context.RequestAborted);

        if (!isAcquired)
        {
            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            context.Response.Headers.RetryAfter = settings.Value.RetryAfterSeconds.ToString();
            return;
        }

        await next(context);
    }
}

public static class ApiRateLimitExtensions
{
    public static IServiceCollection AddApiRateLimiting(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ApiRateLimitSettings>()
            .Bind(configuration.GetSection(ApiRateLimitSettings.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                settings => string.IsNullOrWhiteSpace(settings.SharedStorageDirectory) || settings.QueueLimit == 0,
                $"{ApiRateLimitSettings.SectionName}:{nameof(ApiRateLimitSettings.QueueLimit)} must be 0 when shared storage is enabled.")
            .ValidateOnStart();

        services.AddSingleton<IApiRequestRateLimiter>(serviceProvider =>
        {
            ApiRateLimitSettings settings = serviceProvider.GetRequiredService<IOptions<ApiRateLimitSettings>>().Value;
            OpenIdSettings openIdSettings = serviceProvider.GetRequiredService<IOptions<OpenIdSettings>>().Value;

            if (!string.IsNullOrWhiteSpace(settings.SharedStorageDirectory))
                return new SharedFileApiRequestRateLimiter(settings, openIdSettings);

            return new InMemoryApiRequestRateLimiter(settings, openIdSettings);
        });

        return services;
    }

    public static IApplicationBuilder UseApiRateLimiting(this IApplicationBuilder app) =>
        app.UseMiddleware<ApiRateLimitMiddleware>();

    internal static ApiRateLimitPartition GetPartition(
        HttpContext context, ApiRateLimitSettings settings, OpenIdSettings openIdSettings)
    {
        bool mutation = HttpMethods.IsPost(context.Request.Method) ||
            HttpMethods.IsPut(context.Request.Method) ||
            HttpMethods.IsPatch(context.Request.Method) ||
            HttpMethods.IsDelete(context.Request.Method);

        int limit = mutation
            ? settings.MutationRequestsPerMinute
            : settings.ReadRequestsPerMinute;

        string? identityClaim = context.User.FindFirst(openIdSettings.UserIdentityIdClaim)?.Value;

        string identity = identityClaim == null
            ? context.User.Identity?.Name ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown"
            : $"{context.User.FindFirst("tid")?.Value ?? "unknown-tenant"}:{identityClaim}";

        return new ApiRateLimitPartition(
            $"{identity}:{(mutation ? "mutation" : "read")}", limit);
    }
}

internal readonly record struct ApiRateLimitPartition(string Key, int Limit);

public interface IApiRequestRateLimiter
{
    ValueTask<bool> TryAcquireAsync(HttpContext context, CancellationToken cancellationToken);
}

/// <summary>
/// Uses the framework token-bucket limiter when the application runs locally. Its counters are
/// intentionally process-local and disappear when the Visual Studio process stops.
/// </summary>
internal sealed class InMemoryApiRequestRateLimiter : IApiRequestRateLimiter, IDisposable
{
    private readonly PartitionedRateLimiter<HttpContext> _limiter;

    public InMemoryApiRequestRateLimiter(ApiRateLimitSettings settings, OpenIdSettings openIdSettings)
    {
        _limiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        {
            ApiRateLimitPartition partition = ApiRateLimitExtensions.GetPartition(context, settings, openIdSettings);

            return RateLimitPartition.GetTokenBucketLimiter(
                partition.Key,
                _ => new TokenBucketRateLimiterOptions
                {
                    TokenLimit = partition.Limit,
                    TokensPerPeriod = partition.Limit,
                    ReplenishmentPeriod = TimeSpan.FromSeconds(settings.ReplenishmentPeriodSeconds),
                    AutoReplenishment = true,
                    QueueLimit = settings.QueueLimit,
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst
                });
        });
    }

    public async ValueTask<bool> TryAcquireAsync(HttpContext context, CancellationToken cancellationToken)
    {
        using RateLimitLease lease = await _limiter.AcquireAsync(context, 1, cancellationToken);
        return lease.IsAcquired;
    }

    public void Dispose() => _limiter.Dispose();
}

/// <summary>
/// Persists each token bucket in a shared directory and locks its state file while updating it.
/// The exclusive file handle makes the read/decrement/write operation atomic across application
/// processes, preventing two Docker replicas from independently granting the same token.
/// </summary>
internal sealed class SharedFileApiRequestRateLimiter : IApiRequestRateLimiter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly TimeSpan LockRetryDelay = TimeSpan.FromMilliseconds(20);

    private readonly ApiRateLimitSettings _settings;
    private readonly OpenIdSettings _openIdSettings;
    private readonly string _directory;

    public SharedFileApiRequestRateLimiter(ApiRateLimitSettings settings, OpenIdSettings openIdSettings)
    {
        _settings = settings;
        _openIdSettings = openIdSettings;
        _directory = Path.GetFullPath(settings.SharedStorageDirectory!);
        Directory.CreateDirectory(_directory);
    }

    public async ValueTask<bool> TryAcquireAsync(HttpContext context, CancellationToken cancellationToken)
    {
        ApiRateLimitPartition partition = ApiRateLimitExtensions.GetPartition(context, _settings, _openIdSettings);
        string path = GetBucketPath(partition.Key);

        await using FileStream stream = await OpenExclusiveAsync(path, cancellationToken);
        DateTimeOffset now = DateTimeOffset.UtcNow;
        BucketState state = await ReadStateAsync(stream, partition.Limit, now, cancellationToken);
        state = state.Replenish(now, partition.Limit, TimeSpan.FromSeconds(_settings.ReplenishmentPeriodSeconds));

        bool acquired = state.Tokens > 0;
        if (acquired)
            state = state with { Tokens = state.Tokens - 1 };

        await WriteStateAsync(stream, state, cancellationToken);
        return acquired;
    }

    private static async Task<FileStream> OpenExclusiveAsync(string path, CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                return new FileStream(
                    path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None,
                    bufferSize: 4096, FileOptions.Asynchronous | FileOptions.WriteThrough);
            }
            catch (IOException)
            {
                // Another instance is updating this bucket. Wait briefly and retry until either
                // the lock becomes available or the HTTP request is cancelled.
                await Task.Delay(LockRetryDelay, cancellationToken);
            }
        }
    }

    private static async Task<BucketState> ReadStateAsync(
        FileStream stream, int tokenLimit, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (stream.Length == 0)
            return new BucketState(tokenLimit, now);

        stream.Position = 0;
        BucketState? state = await JsonSerializer.DeserializeAsync<BucketState>(stream, JsonOptions, cancellationToken);
        return state ?? throw new InvalidDataException("The shared rate-limit bucket is empty or invalid.");
    }

    private static async Task WriteStateAsync(
        FileStream stream, BucketState state, CancellationToken cancellationToken)
    {
        stream.Position = 0;
        stream.SetLength(0);
        await JsonSerializer.SerializeAsync(stream, state, JsonOptions, cancellationToken);
        await stream.FlushAsync(cancellationToken);
        stream.Flush(flushToDisk: true);
    }

    private string GetBucketPath(string partitionKey)
    {
        string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(partitionKey)));
        return Path.Combine(_directory, $"{hash}.json");
    }

    private sealed record BucketState(int Tokens, DateTimeOffset ReplenishedAt)
    {
        public BucketState Replenish(DateTimeOffset now, int tokenLimit, TimeSpan period)
        {
            if (now <= ReplenishedAt || now - ReplenishedAt < period)
                return this with { Tokens = Math.Clamp(Tokens, 0, tokenLimit) };

            long elapsedPeriods = (now - ReplenishedAt).Ticks / period.Ticks;
            return new BucketState(tokenLimit, ReplenishedAt.AddTicks(elapsedPeriods * period.Ticks));
        }
    }
}
