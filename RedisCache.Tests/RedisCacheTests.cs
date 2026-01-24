using System.Text.Json;
using Moq;
using R3Polska.Cache.Redis;
using R3Polska.Cache.Redis.Contract;
using RedisCache.Tests.Helpers;
using StackExchange.Redis;

namespace RedisCache.Tests;

public class RedisCacheTests
{
    private readonly Mock<IDatabase> _mockDatabase;
    private readonly Mock<IConnectionMultiplexer> _mockConnection;
    private readonly R3Polska.Cache.Redis.RedisCache _cache;

    public RedisCacheTests()
    {
        _mockDatabase = MockRedisHelper.CreateMockDatabase();
        _mockConnection = MockRedisHelper.CreateMockConnection(_mockDatabase);
        _cache = new R3Polska.Cache.Redis.RedisCache(_mockConnection.Object);
    }

    #region GetAsync Tests

    [Fact]
    public async Task GetAsync_WhenKeyDoesNotExist_ShouldReturnDefault()
    {
        // Arrange
        _mockDatabase.Setup(db => db.StringGetAsync("nonexistent", CommandFlags.None))
            .ReturnsAsync(RedisValue.Null);

        // Act
        var result = await _cache.GetAsync<string>("nonexistent");

        // Assert
        result.ShouldBeNull();
    }

    [Fact]
    public async Task GetAsync_WhenValueIsString_ShouldReturnStringDirectly()
    {
        // Arrange
        const string expected = "test value";
        _mockDatabase.Setup(db => db.StringGetAsync("key", CommandFlags.None))
            .ReturnsAsync((RedisValue)expected);

        // Act
        var result = await _cache.GetAsync<string>("key");

        // Assert
        result.ShouldBe(expected);
    }

    [Fact]
    public async Task GetAsync_WhenValueIsObject_ShouldDeserializeFromJson()
    {
        // Arrange
        var testObject = new TestClass { Id = 42, Name = "Test" };
        var json = JsonSerializer.Serialize(testObject);
        _mockDatabase.Setup(db => db.StringGetAsync("key", CommandFlags.None))
            .ReturnsAsync((RedisValue)json);

        // Act
        var result = await _cache.GetAsync<TestClass>("key");

        // Assert
        result.ShouldNotBeNull();
        result.Id.ShouldBe(42);
        result.Name.ShouldBe("Test");
    }

    [Fact]
    public async Task GetAsync_WhenValueIsEmptyString_ShouldReturnDefault()
    {
        // Arrange
        _mockDatabase.Setup(db => db.StringGetAsync("key", CommandFlags.None))
            .ReturnsAsync(RedisValue.EmptyString);

        // Act
        var result = await _cache.GetAsync<string>("key");

        // Assert
        result.ShouldBeNull();
    }

    [Fact]
    public async Task GetAsync_WhenDeserializationFails_ShouldThrowJsonException()
    {
        // Arrange
        _mockDatabase.Setup(db => db.StringGetAsync("key", CommandFlags.None))
            .ReturnsAsync((RedisValue)"invalid json {{{");

        // Act & Assert
        await Should.ThrowAsync<JsonException>(async () => 
            await _cache.GetAsync<TestClass>("key"));
    }

    [Fact]
    public async Task GetAsync_WithEnum_ShouldDeserializeCorrectly()
    {
        // Arrange
        var testObject = new TestClassWithEnum { Status = TestStatus.Active };
        var json = JsonSerializer.Serialize(testObject, new JsonSerializerOptions
        {
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: true) }
        });
        _mockDatabase.Setup(db => db.StringGetAsync("key", CommandFlags.None))
            .ReturnsAsync((RedisValue)json);

        // Act
        var result = await _cache.GetAsync<TestClassWithEnum>("key");

        // Assert
        result.ShouldNotBeNull();
        result.Status.ShouldBe(TestStatus.Active);
    }

    [Fact]
    public async Task GetAsync_WithNullableInt_ShouldDeserializeCorrectly()
    {
        // Arrange
        var testObject = new TestClassWithNullable { Value = 123 };
        var json = JsonSerializer.Serialize(testObject);
        _mockDatabase.Setup(db => db.StringGetAsync("key", CommandFlags.None))
            .ReturnsAsync((RedisValue)json);

        // Act
        var result = await _cache.GetAsync<TestClassWithNullable>("key");

        // Assert
        result.ShouldNotBeNull();
        result.Value.ShouldBe(123);
    }

    #endregion

    #region TryGetValueAsync Tests

    [Fact]
    public async Task TryGetValueAsync_WhenKeyExists_ShouldReturnTrueAndValue()
    {
        // Arrange
        const string expected = "test value";
        _mockDatabase.Setup(db => db.KeyExistsAsync("key", CommandFlags.None))
            .ReturnsAsync(true);
        _mockDatabase.Setup(db => db.StringGetAsync("key", CommandFlags.None))
            .ReturnsAsync((RedisValue)expected);

        // Act
        var (found, value) = await _cache.TryGetValueAsync<string>("key");

        // Assert
        found.ShouldBeTrue();
        value.ShouldBe(expected);
    }

    [Fact]
    public async Task TryGetValueAsync_WhenKeyDoesNotExist_ShouldReturnFalseAndDefault()
    {
        // Arrange
        _mockDatabase.Setup(db => db.KeyExistsAsync("nonexistent", CommandFlags.None))
            .ReturnsAsync(false);

        // Act
        var (found, value) = await _cache.TryGetValueAsync<string>("nonexistent");

        // Assert
        found.ShouldBeFalse();
        value.ShouldBeNull();
    }

    [Fact]
    public async Task TryGetValueAsync_WhenKeyExistsWithObject_ShouldReturnTrueAndDeserializedObject()
    {
        // Arrange
        var testObject = new TestClass { Id = 99, Name = "Found" };
        var json = JsonSerializer.Serialize(testObject);
        _mockDatabase.Setup(db => db.KeyExistsAsync("key", CommandFlags.None))
            .ReturnsAsync(true);
        _mockDatabase.Setup(db => db.StringGetAsync("key", CommandFlags.None))
            .ReturnsAsync((RedisValue)json);

        // Act
        var (found, value) = await _cache.TryGetValueAsync<TestClass>("key");

        // Assert
        found.ShouldBeTrue();
        value.ShouldNotBeNull();
        value.Id.ShouldBe(99);
        value.Name.ShouldBe("Found");
    }

    [Fact]
    public async Task TryGetValueAsync_WhenKeyExistsButValueIsNull_ShouldReturnTrueAndNull()
    {
        // Arrange
        _mockDatabase.Setup(db => db.KeyExistsAsync("key", CommandFlags.None))
            .ReturnsAsync(true);
        _mockDatabase.Setup(db => db.StringGetAsync("key", CommandFlags.None))
            .ReturnsAsync(RedisValue.Null);

        // Act
        var (found, value) = await _cache.TryGetValueAsync<string>("key");

        // Assert
        found.ShouldBeTrue();
        value.ShouldBeNull();
    }

    #endregion

    #region SetAsync (Simple) Tests

    [Fact]
    public async Task SetAsync_WithString_ShouldStoreDirectlyWithoutSerialization()
    {
        // Arrange
        const string value = "test string";
        string? capturedValue = null;
            _mockDatabase.Setup(db => db.StringSetAsync("key", It.IsAny<RedisValue>(), null, false, When.Always, CommandFlags.None))
                .Callback<RedisKey, RedisValue, TimeSpan?, bool, When, CommandFlags>((k, v, exp, keepTtl, when, flags) => 
                capturedValue = v.ToString())
            .ReturnsAsync(true);

        // Act
        await _cache.SetAsync("key", value);

        // Assert
        capturedValue.ShouldBe(value);
            _mockDatabase.Verify(db => db.StringSetAsync("key", It.IsAny<RedisValue>(), null, false, When.Always, It.IsAny<CommandFlags>()), Times.Once);
    }

    [Fact]
    public async Task SetAsync_WithObject_ShouldSerializeToJson()
    {
        // Arrange
        var testObject = new TestClass { Id = 1, Name = "Test" };
        string? capturedValue = null;
        _mockDatabase.Setup(db => db.StringSetAsync("key", It.IsAny<RedisValue>(), null, false, When.Always, CommandFlags.None))
            .Callback<RedisKey, RedisValue, TimeSpan?, bool, When, CommandFlags>((k, v, exp, keepTtl, when, flags) => 
                capturedValue = v.ToString())
            .ReturnsAsync(true);

        // Act
        await _cache.SetAsync("key", testObject);

        // Assert
        capturedValue.ShouldNotBeNull();
        var deserialized = JsonSerializer.Deserialize<TestClass>(capturedValue!);
        deserialized.ShouldNotBeNull();
        deserialized.Id.ShouldBe(1);
        deserialized.Name.ShouldBe("Test");
    }

    [Fact]
    public async Task SetAsync_WithExpiration_ShouldPassExpirationToRedis()
    {
        // Arrange
        var expiration = TimeSpan.FromMinutes(30);
        TimeSpan? capturedExpiration = null;
        _mockDatabase.Setup(db => db.StringSetAsync("key", It.IsAny<RedisValue>(), It.IsAny<TimeSpan?>(), false, When.Always, CommandFlags.None))
            .Callback<RedisKey, RedisValue, TimeSpan?, bool, When, CommandFlags>((k, v, exp, keepTtl, when, flags) => 
                capturedExpiration = exp)
            .ReturnsAsync(true);

        // Act
        await _cache.SetAsync("key", "value", expiration);

        // Assert
        capturedExpiration.ShouldBe(expiration);
    }

    [Fact]
    public async Task SetAsync_WithNullExpiration_ShouldPassNullToRedis()
    {
        // Arrange
        TimeSpan? capturedExpiration = TimeSpan.FromHours(1);
        _mockDatabase.Setup(db => db.StringSetAsync("key", It.IsAny<RedisValue>(), It.IsAny<TimeSpan?>(), false, When.Always, CommandFlags.None))
            .Callback<RedisKey, RedisValue, TimeSpan?, bool, When, CommandFlags>((k, v, exp, keepTtl, when, flags) => 
                capturedExpiration = exp)
            .ReturnsAsync(true);

        // Act
        await _cache.SetAsync("key", "value", expiration: null);

        // Assert
        capturedExpiration.ShouldBeNull();
    }

    [Fact]
    public async Task SetAsync_WithComplexObject_ShouldSerializeCorrectly()
    {
        // Arrange
        var complexObject = new ComplexTestClass
        {
            Id = 42,
            Items = new List<string> { "item1", "item2" },
            Nested = new TestClass { Id = 1, Name = "Nested" }
        };
        string? capturedValue = null;
        _mockDatabase.Setup(db => db.StringSetAsync("key", It.IsAny<RedisValue>(), null, false, When.Always, CommandFlags.None))
            .Callback<RedisKey, RedisValue, TimeSpan?, bool, When, CommandFlags>((k, v, exp, keepTtl, when, flags) => 
                capturedValue = v.ToString())
            .ReturnsAsync(true);

        // Act
        await _cache.SetAsync("key", complexObject);

        // Assert
        capturedValue.ShouldNotBeNull();
        var deserialized = JsonSerializer.Deserialize<ComplexTestClass>(capturedValue!);
        deserialized.ShouldNotBeNull();
        deserialized.Id.ShouldBe(42);
        deserialized.Items.ShouldContain("item1");
        deserialized.Nested.ShouldNotBeNull();
        deserialized.Nested!.Name.ShouldBe("Nested");
    }

    #endregion

    #region SetAsync (With Options) Tests

    [Fact]
    public async Task SetAsync_WithOptions_WhenAbsoluteExpirationSet_ShouldCalculateExpiration()
    {
        // Arrange
        var options = new RedisCacheEntryOptions
        {
            AbsoluteExpiration = DateTimeOffset.UtcNow.AddMinutes(10)
        };
        TimeSpan? capturedExpiration = null;
        _mockDatabase.Setup(db => db.StringSetAsync("key", It.IsAny<RedisValue>(), It.IsAny<TimeSpan?>(), false, When.Always, CommandFlags.None))
            .Callback<RedisKey, RedisValue, TimeSpan?, bool, When, CommandFlags>((k, v, exp, keepTtl, when, flags) => 
                capturedExpiration = exp)
            .ReturnsAsync(true);

        // Act
        await _cache.SetAsync("key", "value", options);

        // Assert
        capturedExpiration.ShouldNotBeNull();
        capturedExpiration.Value.TotalMinutes.ShouldBeGreaterThan(9);
        capturedExpiration.Value.TotalMinutes.ShouldBeLessThanOrEqualTo(10);
    }

    [Fact]
    public async Task SetAsync_WithOptions_WhenAbsoluteExpirationRelativeToNowSet_ShouldUseIt()
    {
        // Arrange
        var expectedExpiration = TimeSpan.FromHours(2);
        var options = new RedisCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = expectedExpiration
        };
        TimeSpan? capturedExpiration = null;
        _mockDatabase.Setup(db => db.StringSetAsync("key", It.IsAny<RedisValue>(), It.IsAny<TimeSpan?>(), false, When.Always, CommandFlags.None))
            .Callback<RedisKey, RedisValue, TimeSpan?, bool, When, CommandFlags>((k, v, exp, keepTtl, when, flags) => 
                capturedExpiration = exp)
            .ReturnsAsync(true);

        // Act
        await _cache.SetAsync("key", "value", options);

        // Assert
        capturedExpiration.ShouldBe(expectedExpiration);
    }

    [Fact]
    public async Task SetAsync_WithOptions_WhenNoExpirationSet_ShouldPassNull()
    {
        // Arrange
        var options = new RedisCacheEntryOptions();
        TimeSpan? capturedExpiration = TimeSpan.FromDays(1);
        _mockDatabase.Setup(db => db.StringSetAsync("key", It.IsAny<RedisValue>(), It.IsAny<TimeSpan?>(), false, When.Always, CommandFlags.None))
            .Callback<RedisKey, RedisValue, TimeSpan?, bool, When, CommandFlags>((k, v, exp, keepTtl, when, flags) => 
                capturedExpiration = exp)
            .ReturnsAsync(true);

        // Act
        await _cache.SetAsync("key", "value", options);

        // Assert
        capturedExpiration.ShouldBeNull();
    }

    [Fact]
    public async Task SetAsync_WithOptions_WithString_ShouldNotSerialize()
    {
        // Arrange
        const string value = "plain text";
        var options = new RedisCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5) };
        string? capturedValue = null;
        _mockDatabase.Setup(db => db.StringSetAsync("key", It.IsAny<RedisValue>(), It.IsAny<TimeSpan?>(), false, When.Always, CommandFlags.None))
            .Callback<RedisKey, RedisValue, TimeSpan?, bool, When, CommandFlags>((k, v, exp, keepTtl, when, flags) => 
                capturedValue = v.ToString())
            .ReturnsAsync(true);

        // Act
        await _cache.SetAsync("key", value, options);

        // Assert
        capturedValue.ShouldBe(value);
    }

    #endregion

    #region RemoveAsync Tests

    [Fact]
    public async Task RemoveAsync_WhenKeyExists_ShouldReturnTrue()
    {
        // Arrange
        _mockDatabase.Setup(db => db.KeyDeleteAsync("key", CommandFlags.None))
            .ReturnsAsync(true);

        // Act
        var result = await _cache.RemoveAsync("key");

        // Assert
        result.ShouldBeTrue();
        _mockDatabase.Verify(db => db.KeyDeleteAsync("key", It.IsAny<CommandFlags>()), Times.Once);
    }

    [Fact]
    public async Task RemoveAsync_WhenKeyDoesNotExist_ShouldReturnFalse()
    {
        // Arrange
        _mockDatabase.Setup(db => db.KeyDeleteAsync("nonexistent", CommandFlags.None))
            .ReturnsAsync(false);

        // Act
        var result = await _cache.RemoveAsync("nonexistent");

        // Assert
        result.ShouldBeFalse();
    }

    #endregion

    #region ExistsAsync Tests

    [Fact]
    public async Task ExistsAsync_WhenKeyExists_ShouldReturnTrue()
    {
        // Arrange
        _mockDatabase.Setup(db => db.KeyExistsAsync("key", CommandFlags.None))
            .ReturnsAsync(true);

        // Act
        var result = await _cache.ExistsAsync("key");

        // Assert
        result.ShouldBeTrue();
    }

    [Fact]
    public async Task ExistsAsync_WhenKeyDoesNotExist_ShouldReturnFalse()
    {
        // Arrange
        _mockDatabase.Setup(db => db.KeyExistsAsync("nonexistent", CommandFlags.None))
            .ReturnsAsync(false);

        // Act
        var result = await _cache.ExistsAsync("nonexistent");

        // Assert
        result.ShouldBeFalse();
    }

    #endregion

    #region AddToList Tests

    [Fact]
    public async Task AddToList_ShouldCallListRightPush()
    {
        // Arrange
        _mockDatabase.Setup(db => db.ListRightPushAsync("list", "key", When.Always, CommandFlags.None))
            .ReturnsAsync(1);

        // Act
        await _cache.AddToList("list", "key");

        // Assert
        _mockDatabase.Verify(db => db.ListRightPushAsync("list", "key", When.Always, It.IsAny<CommandFlags>()), Times.Once);
    }

    [Fact]
    public async Task AddToList_WithMultipleKeys_ShouldCallMultipleTimes()
    {
        // Arrange
        _mockDatabase.Setup(db => db.ListRightPushAsync("list", It.IsAny<RedisValue>(), When.Always, CommandFlags.None))
            .ReturnsAsync(1);

        // Act
        await _cache.AddToList("list", "key1");
        await _cache.AddToList("list", "key2");
        await _cache.AddToList("list", "key3");

        // Assert
        _mockDatabase.Verify(db => db.ListRightPushAsync("list", It.IsAny<RedisValue>(), When.Always, It.IsAny<CommandFlags>()), Times.Exactly(3));
    }

    #endregion

    #region RemoveFromList Tests

    [Fact]
    public async Task RemoveFromList_ShouldCallListRemove()
    {
        // Arrange
        _mockDatabase.Setup(db => db.ListRemoveAsync("list", "key", It.IsAny<long>(), CommandFlags.None))
            .ReturnsAsync(1);

        // Act
        await _cache.RemoveFromList("list", "key");

        // Assert
        _mockDatabase.Verify(db => db.ListRemoveAsync("list", "key", It.IsAny<long>(), It.IsAny<CommandFlags>()), Times.Once);
    }

    #endregion

    #region PopFromList Tests

    [Fact]
    public async Task PopFromList_WhenListIsEmpty_ShouldReturnDefault()
    {
        // Arrange
        _mockDatabase.Setup(db => db.ListRightPopAsync("list", CommandFlags.None))
            .ReturnsAsync(RedisValue.Null);

        // Act
        var result = await _cache.PopFromList<TestClass>("list");

        // Assert
        result.ShouldBeNull();
    }

    [Fact]
    public async Task PopFromList_WhenListHasItems_ShouldReturnAndDeserializeItem()
    {
        // Arrange
        var testObject = new TestClass { Id = 77, Name = "Popped" };
        var json = JsonSerializer.Serialize(testObject);
        _mockDatabase.Setup(db => db.ListRightPopAsync("list", CommandFlags.None))
            .ReturnsAsync((RedisValue)json);

        // Act
        var result = await _cache.PopFromList<TestClass>("list");

        // Assert
        result.ShouldNotBeNull();
        result.Id.ShouldBe(77);
        result.Name.ShouldBe("Popped");
    }

    [Fact]
    public async Task PopFromList_WithEmptyRedisValue_ShouldReturnDefault()
    {
        // Arrange
        _mockDatabase.Setup(db => db.ListRightPopAsync("list", CommandFlags.None))
            .ReturnsAsync(RedisValue.EmptyString);

        // Act
        var result = await _cache.PopFromList<string>("list");

        // Assert
        result.ShouldBeNull();
    }

    #endregion

    #region ListLength Tests

    [Fact]
    public async Task ListLength_WhenListIsEmpty_ShouldReturnZero()
    {
        // Arrange
        _mockDatabase.Setup(db => db.ListLengthAsync("list", CommandFlags.None))
            .ReturnsAsync(0);

        // Act
        var result = await _cache.ListLength("list");

        // Assert
        result.ShouldBe(0);
    }

    [Fact]
    public async Task ListLength_WhenListHasItems_ShouldReturnCount()
    {
        // Arrange
        _mockDatabase.Setup(db => db.ListLengthAsync("list", CommandFlags.None))
            .ReturnsAsync(5);

        // Act
        var result = await _cache.ListLength("list");

        // Assert
        result.ShouldBe(5);
    }

    #endregion

    #region GetAllFromList Tests

    [Fact]
    public async Task GetAllFromList_WhenListIsEmpty_ShouldReturnEmptyList()
    {
        // Arrange
        _mockDatabase.Setup(db => db.ListRangeAsync("list", It.IsAny<long>(), It.IsAny<long>(), CommandFlags.None))
            .ReturnsAsync(Array.Empty<RedisValue>());

        // Act
        var result = await _cache.GetAllFromList<TestClass>("list");

        // Assert
        result.ShouldNotBeNull();
        result.ShouldBeEmpty();
    }

    [Fact]
    public async Task GetAllFromList_WithStrings_ShouldReturnStringList()
    {
        // Arrange
        var values = new RedisValue[] { "item1", "item2", "item3" };
        _mockDatabase.Setup(db => db.ListRangeAsync("list", It.IsAny<long>(), It.IsAny<long>(), CommandFlags.None))
            .ReturnsAsync(values);

        // Act
        var result = await _cache.GetAllFromList<string>("list");

        // Assert
        result.ShouldNotBeNull();
        result.Count.ShouldBe(3);
        result.ShouldContain("item1");
        result.ShouldContain("item2");
        result.ShouldContain("item3");
    }

    [Fact]
    public async Task GetAllFromList_WithObjects_ShouldDeserializeAll()
    {
        // Arrange
        var obj1 = new TestClass { Id = 1, Name = "First" };
        var obj2 = new TestClass { Id = 2, Name = "Second" };
        var values = new RedisValue[] 
        { 
            JsonSerializer.Serialize(obj1),
            JsonSerializer.Serialize(obj2)
        };
        _mockDatabase.Setup(db => db.ListRangeAsync("list", It.IsAny<long>(), It.IsAny<long>(), CommandFlags.None))
            .ReturnsAsync(values);

        // Act
        var result = await _cache.GetAllFromList<TestClass>("list");

        // Assert
        result.ShouldNotBeNull();
        result.Count.ShouldBe(2);
        result[0].Id.ShouldBe(1);
        result[0].Name.ShouldBe("First");
        result[1].Id.ShouldBe(2);
        result[1].Name.ShouldBe("Second");
    }

    [Fact]
    public async Task GetAllFromList_WithNullValues_ShouldFilterThemOut()
    {
        // Arrange
        var obj1 = new TestClass { Id = 1, Name = "Valid" };
        var values = new RedisValue[] 
        { 
            JsonSerializer.Serialize(obj1),
            RedisValue.Null,
            RedisValue.EmptyString
        };
        _mockDatabase.Setup(db => db.ListRangeAsync("list", It.IsAny<long>(), It.IsAny<long>(), CommandFlags.None))
            .ReturnsAsync(values);

        // Act
        var result = await _cache.GetAllFromList<TestClass>("list");

        // Assert
        result.ShouldNotBeNull();
        result.Count.ShouldBe(1);
        result[0].Id.ShouldBe(1);
    }

    [Fact]
    public async Task GetAllFromList_WithEnums_ShouldDeserializeCorrectly()
    {
        // Arrange
        var obj1 = new TestClassWithEnum { Status = TestStatus.Active };
        var obj2 = new TestClassWithEnum { Status = TestStatus.Inactive };
        var options = new JsonSerializerOptions
        {
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: true) }
        };
        var values = new RedisValue[] 
        { 
            JsonSerializer.Serialize(obj1, options),
            JsonSerializer.Serialize(obj2, options)
        };
        _mockDatabase.Setup(db => db.ListRangeAsync("list", It.IsAny<long>(), It.IsAny<long>(), CommandFlags.None))
            .ReturnsAsync(values);

        // Act
        var result = await _cache.GetAllFromList<TestClassWithEnum>("list");

        // Assert
        result.ShouldNotBeNull();
        result.Count.ShouldBe(2);
        result[0].Status.ShouldBe(TestStatus.Active);
        result[1].Status.ShouldBe(TestStatus.Inactive);
    }

    #endregion

    #region ExecuteBatchAsync Tests

    [Fact]
    public async Task ExecuteBatchAsync_ShouldCreateAndExecuteBatch()
    {
        // Arrange
        var mockBatch = MockRedisHelper.CreateMockBatch();
        _mockDatabase.Setup(db => db.CreateBatch(It.IsAny<object>()))
            .Returns(mockBatch.Object);
        mockBatch.Setup(b => b.StringSetAsync(It.IsAny<RedisKey>(), It.IsAny<RedisValue>(), It.IsAny<TimeSpan?>(), false, When.Always, CommandFlags.None))
            .Returns(Task.FromResult(true));

        // Act
        await _cache.ExecuteBatchAsync(batch =>
        {
            _ = batch.SetAsync("key1", "value1");
            _ = batch.SetAsync("key2", "value2");
        });

        // Assert
        mockBatch.Verify(b => b.Execute(), Times.Once);
        mockBatch.Verify(b => b.StringSetAsync(It.IsAny<RedisKey>(), It.IsAny<RedisValue>(), It.IsAny<TimeSpan?>(), false, When.Always, It.IsAny<CommandFlags>()), Times.Exactly(2));
    }

    [Fact]
    public async Task ExecuteBatchAsync_WithMultipleOperationTypes_ShouldExecuteAll()
    {
        // Arrange
        var mockBatch = MockRedisHelper.CreateMockBatch();
        _mockDatabase.Setup(db => db.CreateBatch(It.IsAny<object>()))
            .Returns(mockBatch.Object);
        mockBatch.Setup(b => b.StringSetAsync(It.IsAny<RedisKey>(), It.IsAny<RedisValue>(), It.IsAny<TimeSpan?>(), false, When.Always, CommandFlags.None))
            .Returns(Task.FromResult(true));
        mockBatch.Setup(b => b.KeyDeleteAsync(It.IsAny<RedisKey>(), CommandFlags.None))
            .Returns(Task.FromResult(true));
        mockBatch.Setup(b => b.ListRightPushAsync(It.IsAny<RedisKey>(), It.IsAny<RedisValue>(), When.Always, CommandFlags.None))
            .Returns(Task.FromResult(1L));

        // Act
        await _cache.ExecuteBatchAsync(batch =>
        {
            _ = batch.SetAsync("key1", "value1");
            _ = batch.RemoveAsync("key2");
            _ = batch.AddToList("list1", "item1");
        });

        // Assert
        mockBatch.Verify(b => b.Execute(), Times.Once);
        mockBatch.Verify(b => b.StringSetAsync(It.IsAny<RedisKey>(), It.IsAny<RedisValue>(), It.IsAny<TimeSpan?>(), false, When.Always, It.IsAny<CommandFlags>()), Times.Once);
        mockBatch.Verify(b => b.KeyDeleteAsync(It.IsAny<RedisKey>(), It.IsAny<CommandFlags>()), Times.Once);
        mockBatch.Verify(b => b.ListRightPushAsync(It.IsAny<RedisKey>(), It.IsAny<RedisValue>(), When.Always, It.IsAny<CommandFlags>()), Times.Once);
    }

    [Fact]
    public async Task ExecuteBatchAsync_WithEmptyBatch_ShouldStillExecute()
    {
        // Arrange
        var mockBatch = MockRedisHelper.CreateMockBatch();
        _mockDatabase.Setup(db => db.CreateBatch(It.IsAny<object>()))
            .Returns(mockBatch.Object);

        // Act
        await _cache.ExecuteBatchAsync(batch => { });

        // Assert
        mockBatch.Verify(b => b.Execute(), Times.Once);
    }

    #endregion

    #region SyncStoreAsync Tests

    [Fact]
    public async Task SyncStoreAsync_WhenStrictIsTrue_ShouldCallSaveWithForegroundSave()
    {
        // Arrange
        var mockServer = new Mock<IServer>();
        var expectedLastSave = DateTime.UtcNow;
        var endpoint = new System.Net.DnsEndPoint("localhost", 6379);

        _mockConnection.Setup(c => c.GetEndPoints(It.IsAny<bool>()))
            .Returns([endpoint]);
        _mockConnection.Setup(c => c.GetServer(endpoint, It.IsAny<object>()))
            .Returns(mockServer.Object);
        mockServer.Setup(s => s.SaveAsync(SaveType.ForegroundSave, CommandFlags.None))
            .Returns(Task.CompletedTask);
        mockServer.Setup(s => s.LastSave(CommandFlags.None))
            .Returns(expectedLastSave);

        // Act
        var result = await _cache.SyncStoreAsync(strict: true);

        // Assert
        mockServer.Verify(s => s.SaveAsync(SaveType.ForegroundSave, CommandFlags.None), Times.Once);
        result.ShouldBe(expectedLastSave);
    }

    [Fact]
    public async Task SyncStoreAsync_WhenStrictIsFalse_ShouldCallSaveWithBackgroundSave()
    {
        // Arrange
        var mockServer = new Mock<IServer>();
        var expectedLastSave = DateTime.UtcNow;
        var endpoint = new System.Net.DnsEndPoint("localhost", 6379);

        _mockConnection.Setup(c => c.GetEndPoints(It.IsAny<bool>()))
            .Returns([endpoint]);
        _mockConnection.Setup(c => c.GetServer(endpoint, It.IsAny<object>()))
            .Returns(mockServer.Object);
        mockServer.Setup(s => s.SaveAsync(SaveType.BackgroundSave, CommandFlags.None))
            .Returns(Task.CompletedTask);
        mockServer.Setup(s => s.LastSave(CommandFlags.None))
            .Returns(expectedLastSave);

        // Act
        var result = await _cache.SyncStoreAsync(strict: false);

        // Assert
        mockServer.Verify(s => s.SaveAsync(SaveType.BackgroundSave, CommandFlags.None), Times.Once);
        result.ShouldBe(expectedLastSave);
    }

    [Fact]
    public async Task SyncStoreAsync_WithDefaultParameter_ShouldUseForegroundSave()
    {
        // Arrange
        var mockServer = new Mock<IServer>();
        var expectedLastSave = new DateTime(2026, 1, 24, 12, 0, 0, DateTimeKind.Utc);
        var endpoint = new System.Net.DnsEndPoint("localhost", 6379);

        _mockConnection.Setup(c => c.GetEndPoints(It.IsAny<bool>()))
            .Returns([endpoint]);
        _mockConnection.Setup(c => c.GetServer(endpoint, It.IsAny<object>()))
            .Returns(mockServer.Object);
        mockServer.Setup(s => s.SaveAsync(SaveType.ForegroundSave, CommandFlags.None))
            .Returns(Task.CompletedTask);
        mockServer.Setup(s => s.LastSave(CommandFlags.None))
            .Returns(expectedLastSave);

        // Act
        var result = await _cache.SyncStoreAsync();

        // Assert
        mockServer.Verify(s => s.SaveAsync(SaveType.ForegroundSave, CommandFlags.None), Times.Once);
        result.ShouldBe(expectedLastSave);
    }

    [Fact]
    public async Task SyncStoreAsync_WhenSaveFails_ShouldThrowException()
    {
        // Arrange
        var mockServer = new Mock<IServer>();
        var endpoint = new System.Net.DnsEndPoint("localhost", 6379);

        _mockConnection.Setup(c => c.GetEndPoints(It.IsAny<bool>()))
            .Returns([endpoint]);
        _mockConnection.Setup(c => c.GetServer(endpoint, It.IsAny<object>()))
            .Returns(mockServer.Object);
        mockServer.Setup(s => s.SaveAsync(SaveType.ForegroundSave, CommandFlags.None))
            .ThrowsAsync(new RedisException("Save failed"));

        // Act & Assert
        await Should.ThrowAsync<RedisException>(async () => 
            await _cache.SyncStoreAsync());
    }

    #endregion

    #region Test Helper Classes

    private class TestClass
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    private class TestClassWithEnum
    {
        public TestStatus Status { get; set; }
    }

    private enum TestStatus
    {
        Active,
        Inactive,
        Pending
    }

    private class TestClassWithNullable
    {
        public int? Value { get; set; }
    }

    private class ComplexTestClass
    {
        public int Id { get; set; }
        public List<string> Items { get; set; } = new();
        public TestClass? Nested { get; set; }
    }

    #endregion
}
