using System.Globalization;
using System.Text.Json;
using R3Polska.Cache.Redis.BddTests.Infrastructure;
using R3Polska.Cache.Redis.BddTests.Models;
using Reqnroll;

namespace R3Polska.Cache.Redis.BddTests.Steps;

[Binding]
public sealed class ListSteps
{
    private readonly ScenarioContext _scenarioContext;

    public ListSteps(ScenarioContext scenarioContext)
    {
        _scenarioContext = scenarioContext;
    }

    private RedisCache Cache => _scenarioContext.Get<RedisCache>(ScenarioKeys.Cache);

    [When(@"I add integer (\d+) to list ""(.*)""")]
    public async Task WhenIAddIntegerToList(int value, string list)
    {
        await Cache.AddToList(list, value.ToString(CultureInfo.InvariantCulture));
    }

    [When(@"I add complex value with id (\d+) and name ""(.*)"" and active (true|false) to list ""(.*)""")]
    public async Task WhenIAddComplexValueToList(int id, string name, bool active, string list)
    {
        var value = new ComplexValue(id, name, active);
        var serialized = JsonSerializer.Serialize(value);
        await Cache.AddToList(list, serialized);
    }

    [Then(@"list ""(.*)"" should contain integer (\d+)")]
    public async Task ThenListShouldContainInteger(string list, int value)
    {
        var items = await Cache.GetAllFromList<int>(list);
        items.ShouldContain(value);
    }

    [Then(@"list ""(.*)"" should contain complex value with id (\d+) name ""(.*)"" and active (true|false)")]
    public async Task ThenListShouldContainComplexValue(string list, int id, string name, bool active)
    {
        var items = await Cache.GetAllFromList<ComplexValue>(list);
        items.ShouldContain(new ComplexValue(id, name, active));
    }
}
