namespace R3Polska.Cache.Redis.Contract;

/// <summary>
/// Interfejs zapewniający operacje cache'owania danych w bazie Redis.
/// Umożliwia zarządzanie pojedynczymi wpisami oraz listami z obsługą wygasania kluczy.
/// </summary>
public interface ICache
{
    /// <summary>
    /// Asynchronicznie pobiera wartość z cache pod podanym kluczem.
    /// </summary>
    /// <typeparam name="T">Typ pobieranej wartości.</typeparam>
    /// <param name="key">Klucz, pod którym przechowywana jest wartość.</param>
    /// <returns>Wartość przechowywana pod kluczem lub null, jeśli klucz nie istnieje.</returns>
    Task<T?> GetAsync<T>(string key);
    
    /// <summary>
    /// Asynchronicznie próbuje pobrać wartość z cache pod podanym kluczem.
    /// </summary>
    /// <typeparam name="T">Typ pobieranej wartości.</typeparam>
    /// <param name="key">Klucz, pod którym przechowywana jest wartość.</param>
    /// <returns>Krotka zawierająca informację czy klucz został znaleziony oraz pobraną wartość.</returns>
    Task<(bool Found, T? Value)> TryGetValueAsync<T>(string key);
    
    /// <summary>
    /// Asynchronicznie zapisuje wartość w cache pod podanym kluczem.
    /// </summary>
    /// <typeparam name="T">Typ zapisywanej wartości.</typeparam>
    /// <param name="key">Klucz, pod którym zostanie zapisana wartość.</param>
    /// <param name="value">Wartość do zapisania.</param>
    /// <param name="expiration">Opcjonalny czas wygaśnięcia klucza. Jeśli null, klucz nie wygasa.</param>
    /// <returns>Zadanie reprezentujące operację asynchroniczną.</returns>
    Task SetAsync<T>(string key, T value, TimeSpan? expiration = null);
    
    /// <summary>
    /// Asynchronicznie zapisuje wartość w cache pod podanym kluczem z zaawansowanymi opcjami.
    /// </summary>
    /// <typeparam name="T">Typ zapisywanej wartości.</typeparam>
    /// <param name="key">Klucz, pod którym zostanie zapisana wartość.</param>
    /// <param name="value">Wartość do zapisania.</param>
    /// <param name="options">Opcje konfiguracji wpisu cache.</param>
    /// <returns>Zadanie reprezentujące operację asynchroniczną.</returns>
    Task SetAsync<T>(string key, T value, RedisCacheEntryOptions options);
    
    /// <summary>
    /// Asynchronicznie usuwa klucz z cache.
    /// </summary>
    /// <param name="key">Klucz do usunięcia.</param>
    /// <returns>True jeśli klucz został usunięty, false jeśli klucz nie istniał.</returns>
    Task<bool> RemoveAsync(string key);
    
    /// <summary>
    /// Asynchronicznie sprawdza, czy klucz istnieje w cache.
    /// </summary>
    /// <param name="key">Klucz do sprawdzenia.</param>
    /// <returns>True jeśli klucz istnieje, false w przeciwnym przypadku.</returns>
    Task<bool> ExistsAsync(string key);
    
    /// <summary>
    /// Asynchronicznie dodaje klucz do listy w Redis.
    /// </summary>
    /// <param name="list">Nazwa listy, do której zostanie dodany klucz.</param>
    /// <param name="key">Klucz do dodania do listy.</param>
    /// <returns>Zadanie reprezentujące operację asynchroniczną.</returns>
    Task AddToList(string list, string key);
    
    /// <summary>
    /// Asynchronicznie usuwa klucz z listy w Redis.
    /// </summary>
    /// <param name="list">Nazwa listy, z której zostanie usunięty klucz.</param>
    /// <param name="key">Klucz do usunięcia z listy.</param>
    /// <returns>Zadanie reprezentujące operację asynchroniczną.</returns>
    Task RemoveFromList(string list, string key);
    
    Task<T?> PopFromList<T>(string list);
    Task<long> ListLength(string list);
    
    /// <summary>
    /// Asynchronicznie pobiera wszystkie elementy z listy w Redis.
    /// </summary>
    /// <typeparam name="T">Typ elementów w liście.</typeparam>
    /// <param name="list">Nazwa listy, z której zostaną pobrane elementy.</param>
    /// <returns>Lista zawierająca wszystkie elementy z Redis.</returns>
    Task<List<T>> GetAllFromList<T>(string list);
    
    /// <summary>
    /// Asynchronicznie wykonuje wsadową operację na Redis.
    /// Pozwala na zgrupowanie wielu operacji w jedną transakcję.
    /// </summary>
    /// <param name="batchOperations">Akcja definiująca operacje do wykonania w wsadzie.</param>
    /// <returns>Zadanie reprezentujące operację asynchroniczną.</returns>
    Task ExecuteBatchAsync(Action<ICacheBatch> batchOperations);
}