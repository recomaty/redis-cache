
using System.Text.Json;
using System.Text.Json.Serialization;
using R3Polska.Cache.Redis.Contract;
using StackExchange.Redis;

namespace R3Polska.Cache.Redis;

/// <summary>
/// Implementacja cache Redis z obsługą serializacji JSON, operacji wsadowych i wygasania.
/// Automatycznie serializuje i deserializuje obiekty, z wyjątkiem wartości typu string.
/// </summary>
public class RedisCache(IConnectionMultiplexer redis) : ICache
{
    private readonly IDatabase _db = redis.GetDatabase();
    private readonly JsonSerializerOptions _options = new()
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: true) }
    };


    /// <summary>
    /// Asynchronicznie wykonuje grupę operacji Redis.
    /// Wszystkie operacje są wykonywane atomowo w ramach jednej transakcji.
    /// </summary>
    /// <param name="batchOperations">Akcja definiująca operacje do wykonania.</param>
    /// <returns>Zadanie reprezentujące operację asynchroniczną.</returns>
    public async Task ExecuteBatchAsync(Action<ICacheBatch> batchOperations)
    {
        var batch = _db.CreateBatch();
        var batchWrapper = new RedisBatchWrapper(batch);
    
        batchOperations(batchWrapper);
    
        batch.Execute();
        await batchWrapper.WaitAll();
    }

    /// <summary>
    /// Asynchronicznie pobiera wartość z cache pod podanym kluczem.
    /// </summary>
    /// <typeparam name="T">Typ pobieranej wartości.</typeparam>
    /// <param name="key">Klucz, pod którym przechowywana jest wartość.</param>
    /// <returns>Wartość przechowywana pod kluczem lub default, jeśli klucz nie istnieje.</returns>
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
    /// Asynchronicznie próbuje pobrać wartość z cache pod podanym kluczem.
    /// </summary>
    /// <typeparam name="T">Typ pobieranej wartości.</typeparam>
    /// <param name="key">Klucz, pod którym przechowywana jest wartość.</param>
    /// <returns>Tuple zawierająca informację czy klucz został znaleziony oraz pobraną wartość.</returns>
    public async Task<(bool Found, T? Value)> TryGetValueAsync<T>(string key)
    {
        var exists = await _db.KeyExistsAsync(key);

        if (!exists) 
            return (false, default);
    
        var value = await GetAsync<T>(key);
        return (true, value);

    }

    /// <summary>
    /// Asynchronicznie zapisuje wartość w cache pod podanym kluczem.
    /// Wartości typu string są zapisywane bezpośrednio, inne typy są serializowane do JSON.
    /// </summary>
    /// <typeparam name="T">Typ zapisywanej wartości.</typeparam>
    /// <param name="key">Klucz, pod którym zostanie zapisana wartość.</param>
    /// <param name="value">Wartość do zapisania.</param>
    /// <param name="expiration">Opcjonalny czas wygaśnięcia klucza.</param>
    /// <returns>Zadanie reprezentujące operację asynchroniczną.</returns>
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
    /// Asynchronicznie zapisuje wartość w cache pod podanym kluczem z zaawansowanymi opcjami wygasania.
    /// </summary>
    /// <typeparam name="T">Typ zapisywanej wartości.</typeparam>
    /// <param name="key">Klucz, pod którym zostanie zapisana wartość.</param>
    /// <param name="value">Wartość do zapisania.</param>
    /// <param name="options">Opcje konfiguracji wpisu cache.</param>
    /// <returns>Zadanie reprezentujące operację asynchroniczną.</returns>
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
    /// Asynchronicznie usuwa klucz z cache.
    /// </summary>
    /// <param name="key">Klucz do usunięcia.</param>
    /// <returns>True jeśli klucz został usunięty, false jeśli klucz nie istniał.</returns>
    public async Task<bool> RemoveAsync(string key)
    {
        return await _db.KeyDeleteAsync(key);
    }

    /// <summary>
    /// Asynchronicznie sprawdza, czy klucz istnieje w cache.
    /// </summary>
    /// <param name="key">Klucz do sprawdzenia.</param>
    /// <returns>True jeśli klucz istnieje, false w przeciwnym przypadku.</returns>
    public async Task<bool> ExistsAsync(string key)
    {
        return await _db.KeyExistsAsync(key);
    }

    /// <summary>
    /// Asynchronicznie dodaje klucz na koniec listy w Redis.
    /// </summary>
    /// <param name="list">Nazwa listy, do której zostanie dodany klucz.</param>
    /// <param name="key">Klucz do dodania do listy.</param>
    /// <returns>Zadanie reprezentujące operację asynchroniczną.</returns>
    public async Task AddToList(string list, string key)
    {
        await _db.ListRightPushAsync(list, key);
    }

    /// <summary>
    /// Asynchronicznie usuwa klucz z listy w Redis.
    /// </summary>
    /// <param name="list">Nazwa listy, z której zostanie usunięty klucz.</param>
    /// <param name="key">Klucz do usunięcia z listy.</param>
    /// <returns>Zadanie reprezentujące operację asynchroniczną.</returns>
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
    /// Asynchronicznie pobiera wszystkie elementy z listy w Redis.
    /// Deserializuje każdy element z JSON do określonego typu.
    /// </summary>
    /// <typeparam name="T">Typ elementów w liście.</typeparam>
    /// <param name="list">Nazwa listy, z której zostaną pobrane elementy.</param>
    /// <returns>Lista zawierająca wszystkie zdeserializowane elementy z Redis.</returns>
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
}