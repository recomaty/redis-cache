
using System.Text.Json;
using System.Text.Json.Serialization;
using R3Polska.Cache.Redis.Contract;
using StackExchange.Redis;

namespace R3Polska.Cache.Redis;

/// <summary>
/// Redis cache implementation with JSON serialization support, batch operations, and expiration.
/// Automatically serializes and deserializes objects, except for string values.
/// </summary>
public class RedisCache(IConnectionMultiplexer redis) : ICache
{
    private readonly IConnectionMultiplexer _redis = redis;
    private readonly IDatabase _db = redis.GetDatabase();
    private readonly JsonSerializerOptions _options = new()
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: true) }
    };


    /// <summary>
    /// Asynchronously executes a group of Redis operations.
    /// All operations are executed atomically within a single transaction.
    /// </summary>
    /// <param name="batchOperations">Action defining operations to execute.</param>
    /// <returns>Task representing the asynchronous operation.</returns>
    public async Task ExecuteBatchAsync(Action<ICacheBatch> batchOperations)
    {
        var batch = _db.CreateBatch();
        var batchWrapper = new RedisBatchWrapper(batch);
    
        batchOperations(batchWrapper);
    
        batch.Execute();
        await batchWrapper.WaitAll();
    }

    /// <summary>
    /// Asynchronously retrieves a value from cache by the given key.
    /// </summary>
    /// <typeparam name="T">Type of the value to retrieve.</typeparam>
    /// <param name="key">Key under which the value is stored.</param>
    /// <returns>Value stored under the key or default if the key does not exist.</returns>
    public async Task<T?> GetAsync<T>(string key)
    {
        var value = await _db.StringGetAsync(key);
    
        if (value.IsNullOrEmpty)
            return default;

        if (typeof(T) == typeof(string))
            return (T)(object)value.ToString();

        return JsonSerializer.Deserialize<T>(value!, _options);
    }

    /// <summary>
    /// Asynchronously attempts to retrieve a value from cache by the given key.
    /// </summary>
    /// <typeparam name="T">Type of the value to retrieve.</typeparam>
    /// <param name="key">Key under which the value is stored.</param>
    /// <returns>Tuple containing information whether the key was found and the retrieved value.</returns>
    public async Task<(bool Found, T? Value)> TryGetValueAsync<T>(string key)
    {
        var exists = await _db.KeyExistsAsync(key);

        if (!exists) 
            return (false, default);
    
        var value = await GetAsync<T>(key);
        return (true, value);

    }

    /// <summary>
    /// Asynchronously stores a value in cache under the given key.
    /// String values are stored directly, other types are serialized to JSON.
    /// </summary>
    /// <typeparam name="T">Type of the value to store.</typeparam>
    /// <param name="key">Key under which the value will be stored.</param>
    /// <param name="value">Value to store.</param>
    /// <param name="expiration">Optional key expiration time.</param>
    /// <returns>Task representing the asynchronous operation.</returns>
    public async Task SetAsync<T>(string key, T value, TimeSpan? expiration = null)
    {
        string serialized;
    
        if (value is string str)
            serialized = str;
        else
            serialized = JsonSerializer.Serialize(value);

        await _db.StringSetAsync(key, serialized, expiration, false);
    }

    /// <summary>
    /// Asynchronously stores a value in cache under the given key with advanced expiration options.
    /// </summary>
    /// <typeparam name="T">Type of the value to store.</typeparam>
    /// <param name="key">Key under which the value will be stored.</param>
    /// <param name="value">Value to store.</param>
    /// <param name="options">Cache entry configuration options.</param>
    /// <returns>Task representing the asynchronous operation.</returns>
    public async Task SetAsync<T>(string key, T value, RedisCacheEntryOptions options)
    {
        string serialized;
    
        if (value is string str)
            serialized = str;
        else
            serialized = JsonSerializer.Serialize(value);

        var expiration = options.GetExpiration();
        await _db.StringSetAsync(key, serialized, expiration, false);
    }

    /// <summary>
    /// Asynchronously removes a key from cache.
    /// </summary>
    /// <param name="key">Key to remove.</param>
    /// <returns>True if the key was removed, false if the key did not exist.</returns>
    public async Task<bool> RemoveAsync(string key)
    {
        return await _db.KeyDeleteAsync(key);
    }

    /// <summary>
    /// Asynchronously checks if a key exists in cache.
    /// </summary>
    /// <param name="key">Key to check.</param>
    /// <returns>True if the key exists, false otherwise.</returns>
    public async Task<bool> ExistsAsync(string key)
    {
        return await _db.KeyExistsAsync(key);
    }

    /// <summary>
    /// Asynchronously adds a key to the end of a list in Redis.
    /// </summary>
    /// <param name="list">Name of the list to which the key will be added.</param>
    /// <param name="key">Key to add to the list.</param>
    /// <returns>Task representing the asynchronous operation.</returns>
    public async Task AddToList(string list, string key)
    {
        await _db.ListRightPushAsync(list, key);
    }

    /// <summary>
    /// Asynchronously removes a key from a list in Redis.
    /// </summary>
    /// <param name="list">Name of the list from which the key will be removed.</param>
    /// <param name="key">Key to remove from the list.</param>
    /// <returns>Task representing the asynchronous operation.</returns>
    public async Task RemoveFromList(string list, string key)
    {
        await _db.ListRemoveAsync(list, key);
    }

    public async Task<T?> PopFromList<T>(string list)
    {
        var item = await _db.ListRightPopAsync(list);
        
        return item.IsNullOrEmpty ? default : JsonSerializer.Deserialize<T>(item!);
    }

    public Task<long> ListLength(string list)
    {
        return _db.ListLengthAsync(list);
    }

    /// <summary>
    /// Asynchronously retrieves all elements from a list in Redis.
    /// Deserializes each element from JSON to the specified type.
    /// </summary>
    /// <typeparam name="T">Type of elements in the list.</typeparam>
    /// <param name="list">Name of the list from which elements will be retrieved.</param>
    /// <returns>List containing all deserialized elements from Redis.</returns>
    public async Task<List<T>> GetAllFromList<T>(string list)
    {
        var range = await _db.ListRangeAsync(list);

        return typeof(T) == typeof(string) ? 
            range
                .Where(r => !r.IsNullOrEmpty)
                .Select(r => (T)(object)r.ToString())
                .ToList()! : 
            range
                .Where(r => !r.IsNullOrEmpty)
                .Select(r => JsonSerializer.Deserialize<T>(r!, _options))
                .ToList()!;
    }

    /// <summary>
    /// Synchronously persists the current database state to disk.
    /// When strict is true, this method blocks until the save operation completes, ensuring all data is flushed to disk.
    /// When strict is false, the save operation runs in the background.
    /// </summary>
    /// <param name="strict">If true, performs a blocking foreground save. If false, performs a background save.</param>
    /// <returns>The timestamp of the last successful save operation.</returns>
    public async Task<DateTime> SyncStoreAsync(bool strict = true)
    {
        var endpoint = _redis.GetEndPoints().First();
        var server = _redis.GetServer(endpoint);
        var saveType = strict ? SaveType.ForegroundSave : SaveType.BackgroundSave;
        await server.SaveAsync(saveType);
        return server.LastSave();
    }
}