using System.Text.Json;
using Moq;
using R3Polska.Cache.Redis;
using RedisCache.Tests.Helpers;
using StackExchange.Redis;

namespace RedisCache.Tests;

public class RedisBatchWrapperTests
{
    private readonly Mock<IBatch> _mockBatch;
    private readonly RedisBatchWrapper _batchWrapper;

    public RedisBatchWrapperTests()
    {
        _mockBatch = MockRedisHelper.CreateMockBatch();
        _batchWrapper = new RedisBatchWrapper(_mockBatch.Object);
    }

    #region SetAsync Tests

    [Fact]
    public async Task SetAsync_WithString_ShouldAddTaskAndCallBatchStringSet()
    {
        // Arrange
        var taskCompletionSource = new TaskCompletionSource<bool>();
        _mockBatch.Setup(b => b.StringSetAsync("key", It.IsAny<RedisValue>(), null, false, When.Always, CommandFlags.None))
            .Returns(taskCompletionSource.Task);

        // Act
        var task = _batchWrapper.SetAsync("key", "value");
        taskCompletionSource.SetResult(true);
        await task;

        // Assert
        _mockBatch.Verify(b => b.StringSetAsync("key", It.IsAny<RedisValue>(), null, false, When.Always, It.IsAny<CommandFlags>()), Times.Once);
    }

    [Fact]
    public async Task SetAsync_WithObject_ShouldSerializeAndAddTask()
    {
        // Arrange
        var testObject = new TestBatchClass { Id = 123, Value = "Test" };
        var taskCompletionSource = new TaskCompletionSource<bool>();
        string? capturedValue = null;
        _mockBatch.Setup(b => b.StringSetAsync("key", It.IsAny<RedisValue>(), null, false, When.Always, CommandFlags.None))
            .Callback<RedisKey, RedisValue, TimeSpan?, bool, When, CommandFlags>((k, v, exp, keepTtl, when, flags) => 
                capturedValue = v.ToString())
            .Returns(taskCompletionSource.Task);

        // Act
        var task = _batchWrapper.SetAsync("key", testObject);
        taskCompletionSource.SetResult(true);
        await task;

        // Assert
        capturedValue.ShouldNotBeNull();
        var deserialized = JsonSerializer.Deserialize<TestBatchClass>(capturedValue!);
        deserialized.ShouldNotBeNull();
        deserialized.Id.ShouldBe(123);
        deserialized.Value.ShouldBe("Test");
    }

    [Fact]
    public async Task SetAsync_WithExpiration_ShouldPassExpirationToBatch()
    {
        // Arrange
        var expiration = TimeSpan.FromMinutes(15);
        var taskCompletionSource = new TaskCompletionSource<bool>();
        TimeSpan? capturedExpiration = null;
        _mockBatch.Setup(b => b.StringSetAsync("key", It.IsAny<RedisValue>(), It.IsAny<TimeSpan?>(), false, When.Always, CommandFlags.None))
            .Callback<RedisKey, RedisValue, TimeSpan?, bool, When, CommandFlags>((k, v, exp, keepTtl, when, flags) => 
                capturedExpiration = exp)
            .Returns(taskCompletionSource.Task);

        // Act
        var task = _batchWrapper.SetAsync("key", "value", expiration);
        taskCompletionSource.SetResult(true);
        await task;

        // Assert
        capturedExpiration.ShouldBe(expiration);
    }

    #endregion

    #region AddToList Tests

    [Fact]
    public async Task AddToList_ShouldAddTaskAndCallBatchListRightPush()
    {
        // Arrange
        var taskCompletionSource = new TaskCompletionSource<long>();
        _mockBatch.Setup(b => b.ListRightPushAsync("list", "key", When.Always, CommandFlags.None))
            .Returns(taskCompletionSource.Task);

        // Act
        var task = _batchWrapper.AddToList("list", "key");
        taskCompletionSource.SetResult(1);
        await task;

        // Assert
        _mockBatch.Verify(b => b.ListRightPushAsync("list", "key", When.Always, It.IsAny<CommandFlags>()), Times.Once);
    }

    [Fact]
    public async Task AddToList_WithMultipleCalls_ShouldAddMultipleTasks()
    {
        // Arrange
        var tcs1 = new TaskCompletionSource<long>();
        var tcs2 = new TaskCompletionSource<long>();
        _mockBatch.Setup(b => b.ListRightPushAsync("list1", "key1", When.Always, CommandFlags.None))
            .Returns(tcs1.Task);
        _mockBatch.Setup(b => b.ListRightPushAsync("list2", "key2", When.Always, CommandFlags.None))
            .Returns(tcs2.Task);

        // Act
        var task1 = _batchWrapper.AddToList("list1", "key1");
        var task2 = _batchWrapper.AddToList("list2", "key2");
        tcs1.SetResult(1);
        tcs2.SetResult(1);
        await Task.WhenAll(task1, task2);

        // Assert
        _mockBatch.Verify(b => b.ListRightPushAsync("list1", "key1", When.Always, It.IsAny<CommandFlags>()), Times.Once);
        _mockBatch.Verify(b => b.ListRightPushAsync("list2", "key2", When.Always, It.IsAny<CommandFlags>()), Times.Once);
    }

    #endregion

    #region RemoveAsync Tests

    [Fact]
    public async Task RemoveAsync_ShouldAddTaskAndCallBatchKeyDelete()
    {
        // Arrange
        var taskCompletionSource = new TaskCompletionSource<bool>();
        _mockBatch.Setup(b => b.KeyDeleteAsync("key", CommandFlags.None))
            .Returns(taskCompletionSource.Task);

        // Act
        var task = _batchWrapper.RemoveAsync("key");
        taskCompletionSource.SetResult(true);
        await task;

        // Assert
        _mockBatch.Verify(b => b.KeyDeleteAsync("key", It.IsAny<CommandFlags>()), Times.Once);
    }

    [Fact]
    public async Task RemoveAsync_WithMultipleKeys_ShouldAddMultipleTasks()
    {
        // Arrange
        var tcs1 = new TaskCompletionSource<bool>();
        var tcs2 = new TaskCompletionSource<bool>();
        var tcs3 = new TaskCompletionSource<bool>();
        _mockBatch.Setup(b => b.KeyDeleteAsync("key1", CommandFlags.None))
            .Returns(tcs1.Task);
        _mockBatch.Setup(b => b.KeyDeleteAsync("key2", CommandFlags.None))
            .Returns(tcs2.Task);
        _mockBatch.Setup(b => b.KeyDeleteAsync("key3", CommandFlags.None))
            .Returns(tcs3.Task);

        // Act
        var task1 = _batchWrapper.RemoveAsync("key1");
        var task2 = _batchWrapper.RemoveAsync("key2");
        var task3 = _batchWrapper.RemoveAsync("key3");
        tcs1.SetResult(true);
        tcs2.SetResult(true);
        tcs3.SetResult(true);
        await Task.WhenAll(task1, task2, task3);

        // Assert
        _mockBatch.Verify(b => b.KeyDeleteAsync(It.IsAny<RedisKey>(), It.IsAny<CommandFlags>()), Times.Exactly(3));
    }

    #endregion

    #region RemoveFromList Tests

    [Fact]
    public async Task RemoveFromList_ShouldAddTaskAndCallBatchListRemove()
    {
        // Arrange
        var taskCompletionSource = new TaskCompletionSource<long>();
        _mockBatch.Setup(b => b.ListRemoveAsync("list", "key", It.IsAny<long>(), CommandFlags.None))
            .Returns(taskCompletionSource.Task);

        // Act
        var task = _batchWrapper.RemoveFromList("list", "key");
        taskCompletionSource.SetResult(1);
        await task;

        // Assert
        _mockBatch.Verify(b => b.ListRemoveAsync("list", "key", It.IsAny<long>(), It.IsAny<CommandFlags>()), Times.Once);
    }

    #endregion

    #region WaitAll Tests

    [Fact]
    public async Task WaitAll_WithNoOperations_ShouldCompleteImmediately()
    {
        // Act
        await _batchWrapper.WaitAll();

        // Assert - should complete without exception
        true.ShouldBeTrue(); // No exception thrown
    }

    [Fact]
    public async Task WaitAll_WithSingleOperation_ShouldWaitForCompletion()
    {
        // Arrange
        var tcs = new TaskCompletionSource<bool>();
        _mockBatch.Setup(b => b.StringSetAsync("key", It.IsAny<RedisValue>(), null, false, When.Always, CommandFlags.None))
            .Returns(tcs.Task);

        // Act
        _ = _batchWrapper.SetAsync("key", "value");
        var waitTask = _batchWrapper.WaitAll();
        
        waitTask.IsCompleted.ShouldBeFalse();
        
        tcs.SetResult(true);
        await waitTask;

        // Assert
        waitTask.IsCompleted.ShouldBeTrue();
    }

    [Fact]
    public async Task WaitAll_WithMultipleOperations_ShouldWaitForAllToComplete()
    {
        // Arrange
        var tcs1 = new TaskCompletionSource<bool>();
        var tcs2 = new TaskCompletionSource<long>();
        var tcs3 = new TaskCompletionSource<bool>();
        
        _mockBatch.Setup(b => b.StringSetAsync("key1", It.IsAny<RedisValue>(), null, false, When.Always, CommandFlags.None))
            .Returns(tcs1.Task);
        _mockBatch.Setup(b => b.ListRightPushAsync("list", "key2", When.Always, CommandFlags.None))
            .Returns(tcs2.Task);
        _mockBatch.Setup(b => b.KeyDeleteAsync("key3", CommandFlags.None))
            .Returns(tcs3.Task);

        // Act
        _ = _batchWrapper.SetAsync("key1", "value1");
        _ = _batchWrapper.AddToList("list", "key2");
        _ = _batchWrapper.RemoveAsync("key3");
        
        var waitTask = _batchWrapper.WaitAll();
        waitTask.IsCompleted.ShouldBeFalse();

        // Complete first task
        tcs1.SetResult(true);
        await Task.Delay(10);
        waitTask.IsCompleted.ShouldBeFalse();

        // Complete second task
        tcs2.SetResult(1);
        await Task.Delay(10);
        waitTask.IsCompleted.ShouldBeFalse();

        // Complete third task
        tcs3.SetResult(true);
        await waitTask;

        // Assert
        waitTask.IsCompleted.ShouldBeTrue();
    }

    [Fact]
    public async Task WaitAll_WhenOperationFails_ShouldPropagateException()
    {
        // Arrange
        var tcs = new TaskCompletionSource<bool>();
        _mockBatch.Setup(b => b.StringSetAsync("key", It.IsAny<RedisValue>(), null, false, When.Always, CommandFlags.None))
            .Returns(tcs.Task);

        // Act
        _ = _batchWrapper.SetAsync("key", "value");
        var waitTask = _batchWrapper.WaitAll();
        
        tcs.SetException(new RedisException("Redis operation failed"));

        // Assert
        await Should.ThrowAsync<RedisException>(async () => await waitTask);
    }

    [Fact]
    public async Task WaitAll_WithMixedOperations_ShouldTrackAllTasks()
    {
        // Arrange
        var tcs1 = new TaskCompletionSource<bool>();
        var tcs2 = new TaskCompletionSource<long>();
        var tcs3 = new TaskCompletionSource<bool>();
        var tcs4 = new TaskCompletionSource<long>();
        
        _mockBatch.Setup(b => b.StringSetAsync(It.IsAny<RedisKey>(), It.IsAny<RedisValue>(), It.IsAny<TimeSpan?>(), false, When.Always, CommandFlags.None))
            .Returns(tcs1.Task);
        _mockBatch.Setup(b => b.ListRightPushAsync(It.IsAny<RedisKey>(), It.IsAny<RedisValue>(), When.Always, CommandFlags.None))
            .Returns(tcs2.Task);
        _mockBatch.Setup(b => b.KeyDeleteAsync(It.IsAny<RedisKey>(), CommandFlags.None))
            .Returns(tcs3.Task);
        _mockBatch.Setup(b => b.ListRemoveAsync(It.IsAny<RedisKey>(), It.IsAny<RedisValue>(), It.IsAny<long>(), CommandFlags.None))
            .Returns(tcs4.Task);

        // Act
        _ = _batchWrapper.SetAsync("key", "value", TimeSpan.FromMinutes(5));
        _ = _batchWrapper.AddToList("list1", "item1");
        _ = _batchWrapper.RemoveAsync("key2");
        _ = _batchWrapper.RemoveFromList("list2", "item2");
        
        var waitTask = _batchWrapper.WaitAll();

        // Complete all tasks
        tcs1.SetResult(true);
        tcs2.SetResult(1);
        tcs3.SetResult(true);
        tcs4.SetResult(1);
        
        await waitTask;

        // Assert
        waitTask.IsCompleted.ShouldBeTrue();
    }

    [Fact]
    public async Task WaitAll_CalledMultipleTimes_ShouldWaitForSameTasks()
    {
        // Arrange
        var tcs = new TaskCompletionSource<bool>();
        _mockBatch.Setup(b => b.StringSetAsync("key", It.IsAny<RedisValue>(), null, false, When.Always, CommandFlags.None))
            .Returns(tcs.Task);

        // Act
        _ = _batchWrapper.SetAsync("key", "value");
        var waitTask1 = _batchWrapper.WaitAll();
        var waitTask2 = _batchWrapper.WaitAll();
        
        tcs.SetResult(true);
        await Task.WhenAll(waitTask1, waitTask2);

        // Assert
        waitTask1.IsCompleted.ShouldBeTrue();
        waitTask2.IsCompleted.ShouldBeTrue();
    }

    #endregion

    #region Test Helper Classes

    private class TestBatchClass
    {
        public int Id { get; set; }
        public string Value { get; set; } = string.Empty;
    }

    #endregion
}
