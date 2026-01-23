namespace R3Polska.Cache.Redis.Contract;

/// <summary>
/// Interface enabling batch operations on Redis database.
/// Allows grouping multiple operations into a single transaction.
/// </summary>
public interface ICacheBatch
{
    /// <summary>
    /// Asynchronously stores a value in Redis under the given key.
    /// </summary>
    /// <typeparam name="T">Type of the value to store.</typeparam>
    /// <param name="key">Key under which the value will be stored.</param>
    /// <param name="value">Value to store.</param>
    /// <param name="expiration">Optional key expiration time. If null, the key does not expire.</param>
    /// <returns>Task representing the asynchronous operation.</returns>
    Task SetAsync<T>(string key, T value, TimeSpan? expiration = null);
    
    /// <summary>
    /// Asynchronously adds a key to a list in Redis.
    /// </summary>
    /// <param name="list">Name of the list to which the key will be added.</param>
    /// <param name="key">Key to add to the list.</param>
    /// <returns>Task representing the asynchronous operation.</returns>
    Task AddToList(string list, string key);
    
    /// <summary>
    /// Asynchronously removes a key from Redis.
    /// </summary>
    /// <param name="key">Key to remove.</param>
    /// <returns>Task representing the asynchronous operation.</returns>
    Task RemoveAsync(string key);
    
    /// <summary>
    /// Asynchronously removes a key from a list in Redis.
    /// </summary>
    /// <param name="list">Name of the list from which the key will be removed.</param>
    /// <param name="key">Key to remove from the list.</param>
    /// <returns>Task representing the asynchronous operation.</returns>
    Task RemoveFromList(string list, string key);
}