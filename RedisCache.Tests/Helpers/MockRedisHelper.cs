using Moq;
using StackExchange.Redis;

namespace RedisCache.Tests.Helpers;

/// <summary>
/// Helper class for creating mocked Redis components for unit testing.
/// </summary>
public static class MockRedisHelper
{
    /// <summary>
    /// Creates a mocked IConnectionMultiplexer with a mocked IDatabase.
    /// </summary>
    public static Mock<IConnectionMultiplexer> CreateMockConnection(Mock<IDatabase>? mockDatabase = null)
    {
        mockDatabase ??= CreateMockDatabase();
        var mockConnection = new Mock<IConnectionMultiplexer>();
        mockConnection.Setup(c => c.GetDatabase(It.IsAny<int>(), It.IsAny<object>()))
            .Returns(mockDatabase.Object);
        return mockConnection;
    }

    /// <summary>
    /// Creates a mocked IDatabase.
    /// </summary>
    public static Mock<IDatabase> CreateMockDatabase()
    {
        return new Mock<IDatabase>();
    }

    /// <summary>
    /// Creates a mocked IBatch.
    /// </summary>
    public static Mock<IBatch> CreateMockBatch()
    {
        return new Mock<IBatch>();
    }

    /// <summary>
    /// Converts a string to RedisValue.
    /// </summary>
    public static RedisValue ToRedisValue(string? value)
    {
        return value ?? RedisValue.Null;
    }

    /// <summary>
    /// Converts a string array to RedisValue array.
    /// </summary>
    public static RedisValue[] ToRedisValues(params string[] values)
    {
        return values.Select(v => (RedisValue)v).ToArray();
    }

    /// <summary>
    /// Creates an empty RedisValue (null).
    /// </summary>
    public static RedisValue EmptyRedisValue()
    {
        return RedisValue.Null;
    }
}
