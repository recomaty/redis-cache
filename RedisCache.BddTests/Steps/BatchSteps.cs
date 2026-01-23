using R3Polska.Cache.Redis.BddTests.Infrastructure;
using R3Polska.Cache.Redis.BddTests.Models;
using Reqnroll;

namespace R3Polska.Cache.Redis.BddTests.Steps;

[Binding]
public sealed class BatchSteps
{
    private readonly ScenarioContext _scenarioContext;

    public BatchSteps(ScenarioContext scenarioContext)
    {
        _scenarioContext = scenarioContext;
    }

    private RedisCache Cache => _scenarioContext.Get<RedisCache>(ScenarioKeys.Cache);

    [When(@"I execute a batch that sets integer (\d+) under key ""(.*)"" and complex value with id (\d+) and name ""(.*)"" and active (true|false) under key ""(.*)"" and adds items ""(.*)"" and ""(.*)"" to list ""(.*)""")]
    public async Task WhenIExecuteBatch(int intValue, string intKey, int id, string name, bool active, string complexKey, string item1, string item2, string list)
    {
        var complex = new ComplexValue(id, name, active);

        await Cache.ExecuteBatchAsync(batch =>
        {
            batch.SetAsync(intKey, intValue);
            batch.SetAsync(complexKey, complex);
            batch.AddToList(list, item1);
            batch.AddToList(list, item2);
        });
    }

    [Then(@"list ""(.*)"" contains items ""(.*)"" and ""(.*)""")]
    public async Task ThenListContainsItems(string list, string item1, string item2)
    {
        var items = await Cache.GetAllFromList<string>(list);
        items.ShouldContain(item1);
        items.ShouldContain(item2);
    }
}
