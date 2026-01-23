using R3Polska.Cache.Redis.BddTests.Infrastructure;
using StackExchange.Redis;
using Reqnroll;

namespace R3Polska.Cache.Redis.BddTests.Hooks;

[Binding]
public sealed class RedisHooks
{
    private readonly ScenarioContext _scenarioContext;

    public RedisHooks(ScenarioContext scenarioContext)
    {
        _scenarioContext = scenarioContext;
    }

    [BeforeScenario]
    public async Task BeforeScenario()
    {
        var connection = await ConnectionMultiplexer.ConnectAsync(ValkeyContainerManager.ConnectionString);
        var db = connection.GetDatabase();
        await db.ExecuteAsync("FLUSHDB");

        var cache = new RedisCache(connection);

        _scenarioContext.Set(connection, ScenarioKeys.Connection);
        _scenarioContext.Set(cache, ScenarioKeys.Cache);
    }

    [AfterScenario]
    public async Task AfterScenario()
    {
        if (_scenarioContext.TryGetValue(ScenarioKeys.Connection, out IConnectionMultiplexer? connection) && connection is not null)
        {
            await connection.CloseAsync();
            connection.Dispose();
        }
    }
}
