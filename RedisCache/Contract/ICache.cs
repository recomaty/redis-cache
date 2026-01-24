namespace R3Polska.Cache.Redis.Contract;

/// <summary>
/// Interface providing data caching operations in Redis database.
/// Enables management of individual entries and lists with key expiration support.
/// </summary>
public interface ICache
{
    /// <summary>
    /// Asynchronously retrieves a value from cache by the given key.
    /// </summary>
    /// <typeparam name="T">Type of the value to retrieve.</typeparam>
    /// <param name="key">Key under which the value is stored.</param>
    /// <returns>Value stored under the key or null if the key does not exist.</returns>
    Task<T?> GetAsync<T>(string key);
    
    /// <summary>
    /// Asynchronously attempts to retrieve a value from cache by the given key.
    /// </summary>
    /// <typeparam name="T">Type of the value to retrieve.</typeparam>
    /// <param name="key">Key under which the value is stored.</param>
    /// <returns>Tuple containing information whether the key was found and the retrieved value.</returns>
    Task<(bool Found, T? Value)> TryGetValueAsync<T>(string key);
    
    /// <summary>
    /// Asynchronously stores a value in cache under the given key.
    /// </summary>
    /// <typeparam name="T">Type of the value to store.</typeparam>
    /// <param name="key">Key under which the value will be stored.</param>
    /// <param name="value">Value to store.</param>
    /// <param name="expiration">Optional key expiration time. If null, the key does not expire.</param>
    /// <returns>Task representing the asynchronous operation.</returns>
    Task SetAsync<T>(string key, T value, TimeSpan? expiration = null);
    
    /// <summary>
    /// Asynchronously stores a value in cache under the given key with advanced options.
    /// </summary>
    /// <typeparam name="T">Type of the value to store.</typeparam>
    /// <param name="key">Key under which the value will be stored.</param>
    /// <param name="value">Value to store.</param>
    /// <param name="options">Cache entry configuration options.</param>
    /// <returns>Task representing the asynchronous operation.</returns>
    Task SetAsync<T>(string key, T value, RedisCacheEntryOptions options);
    
    /// <summary>
    /// Asynchronously removes a key from cache.
    /// </summary>
    /// <param name="key">Key to remove.</param>
    /// <returns>True if the key was removed, false if the key did not exist.</returns>
    Task<bool> RemoveAsync(string key);
    
    /// <summary>
    /// Asynchronously checks if a key exists in cache.
    /// </summary>
    /// <param name="key">Key to check.</param>
    /// <returns>True if the key exists, false otherwise.</returns>
    Task<bool> ExistsAsync(string key);
    
    /// <summary>
    /// Asynchronously adds a key to a list in Redis.
    /// </summary>
    /// <param name="list">Name of the list to which the key will be added.</param>
    /// <param name="key">Key to add to the list.</param>
    /// <returns>Task representing the asynchronous operation.</returns>
    Task AddToList(string list, string key);
    
    /// <summary>
    /// Asynchronously removes a key from a list in Redis.
    /// </summary>
    /// <param name="list">Name of the list from which the key will be removed.</param>
    /// <param name="key">Key to remove from the list.</param>
    /// <returns>Task representing the asynchronous operation.</returns>
    Task RemoveFromList(string list, string key);
    
    Task<T?> PopFromList<T>(string list);
    Task<long> ListLength(string list);
    
    /// <summary>
    /// Asynchronously retrieves all elements from a list in Redis.
    /// </summary>
    /// <typeparam name="T">Type of elements in the list.</typeparam>
    /// <param name="list">Name of the list from which elements will be retrieved.</param>
    /// <returns>List containing all elements from Redis.</returns>
    Task<List<T>> GetAllFromList<T>(string list);
    
    /// <summary>
    /// Asynchronously executes a batch operation on Redis.
    /// Allows grouping multiple operations into a single transaction.
    /// </summary>
    /// <param name="batchOperations">Action defining operations to execute in the batch.</param>
    /// <returns>Task representing the asynchronous operation.</returns>
    Task ExecuteBatchAsync(Action<ICacheBatch> batchOperations);

    /// <summary>
    /// Synchronously persists the current database state to disk.
    /// When strict is true, this method blocks until the save operation completes, ensuring all data is flushed to disk.
    /// When strict is false, the save operation runs in the background.
    /// </summary>
    /// <param name="strict">If true, performs a blocking foreground save. If false, performs a background save.</param>
    /// <returns>The timestamp of the last successful save operation.</returns>
    Task<DateTime> SyncStoreAsync(bool strict = true);
}