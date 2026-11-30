using Microsoft.Extensions.Caching.Distributed;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace JbtiEvolution.OraklLearn.Security.Caching;

public sealed record FileDistributedCacheOptions
{
    public required string DirectoryPath { get; init; }
    public TimeSpan DefaultExpiration { get; init; } = TimeSpan.FromDays(14);
    public string FileExtension { get; init; } = ".json";
    public string ReadFailureMessage { get; init; } =
        "Failed to read cache entry for key '{0}' from file '{1}'. Restart the browser.";
}

/// <summary>
/// File-backed distributed cache used to keep MSAL tokens across application
/// restarts when the configured directory is backed by durable storage.
/// </summary>
public sealed class FileDistributedCache : IDistributedCache
{
    private readonly FileDistributedCacheOptions _options;
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    public FileDistributedCache(FileDistributedCacheOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (string.IsNullOrWhiteSpace(options.DirectoryPath))
            throw new ArgumentException("The cache directory is required.", nameof(options));
        if (options.DefaultExpiration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(options), "DefaultExpiration must be greater than zero.");
        if (string.IsNullOrWhiteSpace(options.FileExtension) ||
            options.FileExtension.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new ArgumentException("FileExtension must be a valid file extension.", nameof(options));

        _options = options;
    }

    public byte[]? Get(string key) => GetAsync(key).GetAwaiter().GetResult();

    public async Task<byte[]?> GetAsync(string key, CancellationToken token = default)
    {
        CacheEntry? entry = await ReadEntryAsync(key, token);
        if (entry is null) return null;

        DateTimeOffset now = DateTimeOffset.UtcNow;
        if (entry.ExpiresAt <= now)
        {
            await RemoveAsync(key, token);
            return null;
        }

        if (entry.SlidingExpirationSeconds is not null)
            await WriteEntryAsync(key, entry.Refresh(now), token);

        return Convert.FromBase64String(entry.Value);
    }

    public void Set(string key, byte[] value, DistributedCacheEntryOptions options) =>
        SetAsync(key, value, options).GetAwaiter().GetResult();

    public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        return WriteEntryAsync(key, CacheEntry.Create(value, options, now, _options.DefaultExpiration), token);
    }

    public void Refresh(string key) => RefreshAsync(key).GetAwaiter().GetResult();

    public async Task RefreshAsync(string key, CancellationToken token = default)
    {
        CacheEntry? entry = await ReadEntryAsync(key, token);
        if (entry is null) return;

        DateTimeOffset now = DateTimeOffset.UtcNow;
        if (entry.ExpiresAt <= now)
        {
            await RemoveAsync(key, token);
            return;
        }

        if (entry.SlidingExpirationSeconds is not null)
            await WriteEntryAsync(key, entry.Refresh(now), token);
    }

    public void Remove(string key) => RemoveAsync(key).GetAwaiter().GetResult();

    public Task RemoveAsync(string key, CancellationToken token = default)
    {
        string path = GetPath(key);
        if (File.Exists(path)) File.Delete(path);
        return Task.CompletedTask;
    }

    private async Task<CacheEntry?> ReadEntryAsync(string key, CancellationToken token)
    {
        string path = GetPath(key);
        if (!File.Exists(path)) return null;

        try
        {
            await using FileStream stream = File.OpenRead(path);
            return await JsonSerializer.DeserializeAsync<CacheEntry>(stream, _jsonOptions, token);
        }
        catch (JsonException)
        {
            await RemoveAsync(key, token);
            return null;
        }
        catch (IOException exception)
        {
            throw new Exception(string.Format(_options.ReadFailureMessage, key, path), exception);
        }
    }

    private async Task WriteEntryAsync(string key, CacheEntry entry, CancellationToken token)
    {
        Directory.CreateDirectory(_options.DirectoryPath);
        string path = GetPath(key);
        string tempPath = $"{path}.{Guid.NewGuid():N}.tmp";

        await using (FileStream stream = File.Create(tempPath))
        {
            await JsonSerializer.SerializeAsync(stream, entry, _jsonOptions, token);
        }

        File.Move(tempPath, path, overwrite: true);
    }

    private string GetPath(string key)
    {
        string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
        string extension = _options.FileExtension.StartsWith('.')
            ? _options.FileExtension
            : $".{_options.FileExtension}";
        return Path.Combine(_options.DirectoryPath, $"{hash}{extension}");
    }

    private sealed record CacheEntry(
        string Value,
        DateTimeOffset ExpiresAt,
        DateTimeOffset? AbsoluteExpiration,
        double? SlidingExpirationSeconds)
    {
        public static CacheEntry Create(
            byte[] value,
            DistributedCacheEntryOptions options,
            DateTimeOffset now,
            TimeSpan defaultExpiration)
        {
            DateTimeOffset? absoluteExpiration = options.AbsoluteExpiration;
            if (absoluteExpiration is null && options.AbsoluteExpirationRelativeToNow is not null)
                absoluteExpiration = now.Add(options.AbsoluteExpirationRelativeToNow.Value);

            DateTimeOffset expiresAt = absoluteExpiration ??
                (options.SlidingExpiration is not null
                    ? now.Add(options.SlidingExpiration.Value)
                    : now.Add(defaultExpiration));

            return new CacheEntry(
                Convert.ToBase64String(value),
                expiresAt,
                absoluteExpiration,
                options.SlidingExpiration?.TotalSeconds);
        }

        public CacheEntry Refresh(DateTimeOffset now)
        {
            if (SlidingExpirationSeconds is null) return this;
            DateTimeOffset slidingExpiration = now.AddSeconds(SlidingExpirationSeconds.Value);
            DateTimeOffset expiresAt = AbsoluteExpiration is not null && AbsoluteExpiration < slidingExpiration
                ? AbsoluteExpiration.Value
                : slidingExpiration;
            return this with { ExpiresAt = expiresAt };
        }
    }
}
