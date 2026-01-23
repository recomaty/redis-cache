namespace R3Polska.Cache.Redis.Contract;

/// <summary>
/// Interfejs umożliwiający wykonywanie wsadowych operacji na bazie danych Redis.
/// Pozwala na grupowanie wielu operacji w jedną transakcję.
/// </summary>
public interface ICacheBatch
{
    /// <summary>
    /// Asynchronicznie zapisuje wartość w Redis pod podanym kluczem.
    /// </summary>
    /// <typeparam name="T">Typ zapisywanej wartości.</typeparam>
    /// <param name="key">Klucz, pod którym zostanie zapisana wartość.</param>
    /// <param name="value">Wartość do zapisania.</param>
    /// <param name="expiration">Opcjonalny czas wygaśnięcia klucza. Jeśli null, klucz nie wygasa.</param>
    /// <returns>Zadanie reprezentujące operację asynchroniczną.</returns>
    Task SetAsync<T>(string key, T value, TimeSpan? expiration = null);
    
    /// <summary>
    /// Asynchronicznie dodaje klucz do listy w Redis.
    /// </summary>
    /// <param name="list">Nazwa listy, do której zostanie dodany klucz.</param>
    /// <param name="key">Klucz do dodania do listy.</param>
    /// <returns>Zadanie reprezentujące operację asynchroniczną.</returns>
    Task AddToList(string list, string key);
    
    /// <summary>
    /// Asynchronicznie usuwa klucz z Redis.
    /// </summary>
    /// <param name="key">Klucz do usunięcia.</param>
    /// <returns>Zadanie reprezentujące operację asynchroniczną.</returns>
    Task RemoveAsync(string key);
    
    /// <summary>
    /// Asynchronicznie usuwa klucz z listy w Redis.
    /// </summary>
    /// <param name="list">Nazwa listy, z której zostanie usunięty klucz.</param>
    /// <param name="key">Klucz do usunięcia z listy.</param>
    /// <returns>Zadanie reprezentujące operację asynchroniczną.</returns>
    Task RemoveFromList(string list, string key);
}