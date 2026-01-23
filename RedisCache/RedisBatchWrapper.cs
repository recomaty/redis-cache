namespace R3Polska.Cache.Redis;
using System.Text.Json;
using System.Text.Json.Serialization;
using R3Polska.Cache.Redis.Contract;
using StackExchange.Redis;

/// <summary>
/// Wrapper for Redis batch operations that tracks all tasks for synchronization.
/// </summary>
internal class RedisBatchWrapper(IBatch batch) : ICacheBatch
{
    private readonly List<Task> _tasks = [];

    /// <summary>
    /// Adds a value write operation.
    /// </summary>
    /// <typeparam name="T">Type of the value to store.</typeparam>
    /// <param name="key">Key under which the value will be stored.</param>
    /// <param name="value">Value to store.</param>
    /// <param name="expiration">Optional key expiration time.</param>
    /// <returns>Task representing the write operation.</returns>
    public Task SetAsync<T>(string key, T value, TimeSpan? expiration = null)
    {
        string serialized;
        if (value is string str)
            serialized = str;
        else
            serialized = JsonSerializer.Serialize(value);

        var task = batch.StringSetAsync(key, serialized, expiration, false);
        _tasks.Add(task);
        return task;
    }

    /// <summary>
    /// Adds an operation to add a key to a list.
    /// </summary>
    /// <param name="list">Name of the list to which the key will be added.</param>
    /// <param name="key">Key to add to the list.</param>
    /// <returns>Task representing the add operation.</returns>
    public Task AddToList(string list, string key)
    {
        var task = batch.ListRightPushAsync(list, key);
        _tasks.Add(task);
        return task;
    }

    /// <summary>
    /// Adds a key removal operation.
    /// </summary>
    /// <param name="key">Key to remove.</param>
    /// <returns>Task representing the removal operation.</returns>
    public Task RemoveAsync(string key)
    {
        var task = batch.KeyDeleteAsync(key);
        _tasks.Add(task);
        return task;
    }

    /// <summary>
    /// Adds an operation to remove a key from a list.
    /// </summary>
    /// <param name="list">Name of the list from which the key will be removed.</param>
    /// <param name="key">Key to remove from the list.</param>
    /// <returns>Task representing the removal operation.</returns>
    public Task RemoveFromList(string list, string key)
    {
        var task = batch.ListRemoveAsync(list, key);
        _tasks.Add(task);
        return task;
    }

    /// <summary>
    /// Waits for all operations in the batch to complete.
    /// </summary>
    /// <returns>Task that completes when all batch operations are finished.</returns>
    public Task WaitAll() => Task.WhenAll(_tasks);
}