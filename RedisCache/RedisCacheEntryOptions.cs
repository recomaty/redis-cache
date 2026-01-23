namespace R3Polska.Cache.Redis;

/// <summary>
/// Redis cache entry configuration options specifying expiration time.
/// Enables setting absolute or relative expiration time and sliding expiration.
/// </summary>
public class RedisCacheEntryOptions
{
    /// <summary>
    /// Gets or sets the absolute expiration date of the cache entry.
    /// Specifies the exact moment when the entry will be removed.
    /// </summary>
    public DateTimeOffset? AbsoluteExpiration { get; set; }

    /// <summary>
    /// Gets or sets the absolute expiration time relative to the current time.
    /// Specifies how long from now the entry will be valid.
    /// </summary>
    public TimeSpan? AbsoluteExpirationRelativeToNow { get; set; }

    /// <summary>
    /// Gets the expiration time as TimeSpan for Redis.
    /// Calculates the most appropriate expiration time based on the configured options.
    /// </summary>
    /// <returns>
    /// TimeSpan representing the expiration time or null if no option is set.
    /// For absolute expiration, returns the remaining time until expiration.
    /// </returns>
    public TimeSpan? GetExpiration()
    {
        if (!AbsoluteExpiration.HasValue)
            return AbsoluteExpirationRelativeToNow;
        var expiration = AbsoluteExpiration.Value - DateTimeOffset.UtcNow;
        return expiration > TimeSpan.Zero ? expiration : TimeSpan.Zero;
    }
}