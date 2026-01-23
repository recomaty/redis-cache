namespace R3Polska.Cache.Redis;

/// <summary>
/// Opcje konfiguracji wpisu cache Redis określające czas wygaśnięcia.
/// Umożliwia ustawienie absolutnego lub względnego czasu wygaśnięcia oraz wygaśnięcia przesuwnego.
/// </summary>
public class RedisCacheEntryOptions
{
    /// <summary>
    /// Pobiera lub ustawia absolutną datę wygaśnięcia wpisu cache.
    /// Określa dokładny moment, w którym wpis zostanie usunięty.
    /// </summary>
    public DateTimeOffset? AbsoluteExpiration { get; set; }

    /// <summary>
    /// Pobiera lub ustawia absolutny czas wygaśnięcia względem obecnego czasu.
    /// Określa jak długo od teraz wpis będzie ważny.
    /// </summary>
    public TimeSpan? AbsoluteExpirationRelativeToNow { get; set; }

    /// <summary>
    /// Pobiera czas wygaśnięcia jako TimeSpan dla Redis.
    /// Oblicza najbardziej odpowiedni czas wygaśnięcia na podstawie ustawionych opcji.
    /// </summary>
    /// <returns>
    /// TimeSpan reprezentujący czas wygaśnięcia lub null, jeśli nie ustawiono żadnej opcji.
    /// W przypadku absolutnego wygaśnięcia zwraca pozostały czas do wygaśnięcia.
    /// </returns>
    public TimeSpan? GetExpiration()
    {
        if (!AbsoluteExpiration.HasValue)
            return AbsoluteExpirationRelativeToNow;
        var expiration = AbsoluteExpiration.Value - DateTimeOffset.UtcNow;
        return expiration > TimeSpan.Zero ? expiration : TimeSpan.Zero;
    }
}