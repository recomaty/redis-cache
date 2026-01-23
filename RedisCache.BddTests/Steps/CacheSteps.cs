using R3Polska.Cache.Redis.BddTests.Infrastructure;
using R3Polska.Cache.Redis.BddTests.Models;
using Reqnroll;

namespace R3Polska.Cache.Redis.BddTests.Steps;

[Binding]
public sealed class CacheSteps
{
    private readonly ScenarioContext _scenarioContext;

    public CacheSteps(ScenarioContext scenarioContext)
    {
        _scenarioContext = scenarioContext;
    }

    private RedisCache Cache => _scenarioContext.Get<RedisCache>(ScenarioKeys.Cache);

    [Given("a Redis cache")]
    public void GivenARedisCache()
    {
        Cache.ShouldNotBeNull();
    }

    [When(@"I set integer (\d+) under key ""(.*)""")]
    public async Task WhenISetIntegerUnderKey(int value, string key)
    {
        await Cache.SetAsync(key, value);
    }

    [When(@"I set complex value with id (\d+) and name ""(.*)"" and active (true|false) under key ""(.*)""")]
    public async Task WhenISetComplexValueUnderKey(int id, string name, bool active, string key)
    {
        var value = new ComplexValue(id, name, active);
        await Cache.SetAsync(key, value);
    }

    [When(@"I set integer (\d+) under key ""(.*)"" with expiration (\d+) seconds")]
    public async Task WhenISetIntegerWithExpiration(int value, string key, int seconds)
    {
        _scenarioContext.Set(DateTimeOffset.UtcNow, ScenarioKeys.ExpirationStart);
        await Cache.SetAsync(key, value, TimeSpan.FromSeconds(seconds));
    }

    [When(@"I remove key ""(.*)""")]
    public async Task WhenIRemoveKey(string key)
    {
        await Cache.RemoveAsync(key);
    }

    [Then(@"getting integer under key ""(.*)"" returns (\d+)")]
    public async Task ThenGettingIntegerReturns(string key, int expected)
    {
        var value = await Cache.GetAsync<int>(key);
        value.ShouldBe(expected);
    }

    [Then(@"getting complex value under key ""(.*)"" returns id (\d+) name ""(.*)"" and active (true|false)")]
    public async Task ThenGettingComplexReturns(string key, int id, string name, bool active)
    {
        var value = await Cache.GetAsync<ComplexValue>(key);
        value.ShouldBe(new ComplexValue(id, name, active));
    }

    [Then(@"key ""(.*)"" should not exist")]
    public async Task ThenKeyShouldNotExist(string key)
    {
        var exists = await Cache.ExistsAsync(key);
        exists.ShouldBeFalse();
    }

    [Then(@"after (\d+) seconds key ""(.*)"" should exist")]
    public async Task ThenAfterSecondsKeyShouldExist(int seconds, string key)
    {
        await WaitUntilSecondsFromStart(seconds);
        var exists = await Cache.ExistsAsync(key);
        exists.ShouldBeTrue();
    }

    [Then(@"after (\d+) seconds key ""(.*)"" should not exist")]
    public async Task ThenAfterSecondsKeyShouldNotExist(int seconds, string key)
    {
        await WaitUntilSecondsFromStart(seconds);
        var exists = await Cache.ExistsAsync(key);
        exists.ShouldBeFalse();
    }

    private async Task WaitUntilSecondsFromStart(int seconds)
    {
        if (!_scenarioContext.TryGetValue(ScenarioKeys.ExpirationStart, out DateTimeOffset start))
            return;

        var target = start.AddSeconds(seconds);
        var delay = target - DateTimeOffset.UtcNow;
        if (delay > TimeSpan.Zero)
        {
            await Task.Delay(delay);
        }
    }
}
