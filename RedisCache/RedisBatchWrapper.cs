namespace R3Polska.Cache.Redis;
using System.Text.Json;
using System.Text.Json.Serialization;
using R3Polska.Cache.Redis.Contract;
using StackExchange.Redis;

/// <summary>
/// Wrapper dla operacji batchowych Redis, który śledzi wszystkie zadania w celu ich synchronizacji.
/// </summary>
internal class RedisBatchWrapper(IBatch batch) : ICacheBatch
{
    private readonly List<Task> _tasks = [];

    /// <summary>
    /// Dodaje operację zapisu wartości.
    /// </summary>
    /// <typeparam name="T">Typ zapisywanej wartości.</typeparam>
    /// <param name="key">Klucz, pod którym zostanie zapisana wartość.</param>
    /// <param name="value">Wartość do zapisania.</param>
    /// <param name="expiration">Opcjonalny czas wygaśnięcia klucza.</param>
    /// <returns>Zadanie reprezentujące operację zapisu.</returns>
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
    /// Dodaje operację dodania klucza do listy.
    /// </summary>
    /// <param name="list">Nazwa listy, do której zostanie dodany klucz.</param>
    /// <param name="key">Klucz do dodania do listy.</param>
    /// <returns>Zadanie reprezentujące operację dodania.</returns>
    public Task AddToList(string list, string key)
    {
        var task = batch.ListRightPushAsync(list, key);
        _tasks.Add(task);
        return task;
    }

    /// <summary>
    /// Dodaje operację usunięcia klucza.
    /// </summary>
    /// <param name="key">Klucz do usunięcia.</param>
    /// <returns>Zadanie reprezentujące operację usunięcia.</returns>
    public Task RemoveAsync(string key)
    {
        var task = batch.KeyDeleteAsync(key);
        _tasks.Add(task);
        return task;
    }

    /// <summary>
    /// Dodaje operację usunięcia klucza z listy.
    /// </summary>
    /// <param name="list">Nazwa listy, z której zostanie usunięty klucz.</param>
    /// <param name="key">Klucz do usunięcia z listy.</param>
    /// <returns>Zadanie reprezentujące operację usunięcia.</returns>
    public Task RemoveFromList(string list, string key)
    {
        var task = batch.ListRemoveAsync(list, key);
        _tasks.Add(task);
        return task;
    }

    /// <summary>
    /// Oczekuje na zakończenie wszystkich operacji w batchu.
    /// </summary>
    /// <returns>Zadanie, które kończy się, gdy wszystkie operacje wsadu są zakończone.</returns>
    public Task WaitAll() => Task.WhenAll(_tasks);
}