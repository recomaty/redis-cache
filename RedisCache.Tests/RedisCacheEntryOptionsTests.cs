using R3Polska.Cache.Redis;

namespace RedisCache.Tests;

public class RedisCacheEntryOptionsTests
{
    [Fact]
    public void GetExpiration_WhenAllPropertiesAreNull_ShouldReturnNull()
    {
        // Arrange
        var options = new RedisCacheEntryOptions();

        // Act
        var result = options.GetExpiration();

        // Assert
        result.ShouldBeNull();
    }

    [Fact]
    public void GetExpiration_WhenOnlyAbsoluteExpirationRelativeToNowIsSet_ShouldReturnIt()
    {
        // Arrange
        var expected = TimeSpan.FromMinutes(30);
        var options = new RedisCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = expected
        };

        // Act
        var result = options.GetExpiration();

        // Assert
        result.ShouldBe(expected);
    }

    [Fact]
    public void GetExpiration_WhenOnlyAbsoluteExpirationIsSetInFuture_ShouldReturnRemainingTime()
    {
        // Arrange
        var futureTime = DateTimeOffset.UtcNow.AddMinutes(60);
        var options = new RedisCacheEntryOptions
        {
            AbsoluteExpiration = futureTime
        };

        // Act
        var result = options.GetExpiration();

        // Assert
        result.ShouldNotBeNull();
        result.Value.ShouldBeGreaterThan(TimeSpan.FromMinutes(59));
        result.Value.ShouldBeLessThanOrEqualTo(TimeSpan.FromMinutes(60));
    }

    [Fact]
    public void GetExpiration_WhenAbsoluteExpirationIsInPast_ShouldReturnZero()
    {
        // Arrange
        var pastTime = DateTimeOffset.UtcNow.AddMinutes(-10);
        var options = new RedisCacheEntryOptions
        {
            AbsoluteExpiration = pastTime
        };

        // Act
        var result = options.GetExpiration();

        // Assert
        result.ShouldBe(TimeSpan.Zero);
    }

    [Fact]
    public void GetExpiration_WhenAbsoluteExpirationIsExactlyNow_ShouldReturnZero()
    {
        // Arrange
        var options = new RedisCacheEntryOptions
        {
            AbsoluteExpiration = DateTimeOffset.UtcNow
        };

        // Act
        var result = options.GetExpiration();

        // Assert
        result.ShouldBe(TimeSpan.Zero);
    }

    [Fact]
    public void GetExpiration_WhenBothPropertiesAreSet_ShouldPrioritizeAbsoluteExpiration()
    {
        // Arrange
        var futureTime = DateTimeOffset.UtcNow.AddMinutes(10);
        var options = new RedisCacheEntryOptions
        {
            AbsoluteExpiration = futureTime,
            AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1)
        };

        // Act
        var result = options.GetExpiration();

        // Assert
        result.ShouldNotBeNull();
        result.Value.ShouldBeGreaterThan(TimeSpan.FromMinutes(9));
        result.Value.ShouldBeLessThanOrEqualTo(TimeSpan.FromMinutes(10));
    }

    [Fact]
    public void GetExpiration_WhenAbsoluteExpirationIsSetAndRelativeIsNull_ShouldReturnAbsoluteTime()
    {
        // Arrange
        var futureTime = DateTimeOffset.UtcNow.AddSeconds(30);
        var options = new RedisCacheEntryOptions
        {
            AbsoluteExpiration = futureTime,
            AbsoluteExpirationRelativeToNow = null
        };

        // Act
        var result = options.GetExpiration();

        // Assert
        result.ShouldNotBeNull();
        result.Value.ShouldBeGreaterThan(TimeSpan.FromSeconds(29));
        result.Value.ShouldBeLessThanOrEqualTo(TimeSpan.FromSeconds(30));
    }

    [Fact]
    public void GetExpiration_WithVeryLongAbsoluteExpirationRelativeToNow_ShouldReturnIt()
    {
        // Arrange
        var veryLong = TimeSpan.FromDays(365);
        var options = new RedisCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = veryLong
        };

        // Act
        var result = options.GetExpiration();

        // Assert
        result.ShouldBe(veryLong);
    }

    [Fact]
    public void GetExpiration_WithZeroAbsoluteExpirationRelativeToNow_ShouldReturnZero()
    {
        // Arrange
        var options = new RedisCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.Zero
        };

        // Act
        var result = options.GetExpiration();

        // Assert
        result.ShouldBe(TimeSpan.Zero);
    }

    [Fact]
    public void GetExpiration_MultipleCallsWithAbsoluteExpiration_ShouldReturnDecreasingValues()
    {
        // Arrange
        var futureTime = DateTimeOffset.UtcNow.AddSeconds(5);
        var options = new RedisCacheEntryOptions
        {
            AbsoluteExpiration = futureTime
        };

        // Act
        var firstCall = options.GetExpiration();
        Thread.Sleep(100); // Wait a bit
        var secondCall = options.GetExpiration();

        // Assert
        firstCall.ShouldNotBeNull();
        secondCall.ShouldNotBeNull();
        secondCall.Value.ShouldBeLessThan(firstCall.Value);
    }
}
