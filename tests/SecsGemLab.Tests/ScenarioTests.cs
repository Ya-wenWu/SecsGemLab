using SecsGemLab.Core.Definitions;
using SecsGemLab.Core.Gem;
using SecsGemLab.Core.Secs;
using SecsGemLab.Hsms.Links;
using SecsGemLab.Simulator;

namespace SecsGemLab.Tests;

public class ScenarioTests
{
    private static DriverDefinition Definition() => new()
    {
        Name = "Etch-01",
        Variables =
        [
            new VariableDefinition { Id = 2011, Name = "Status", Kind = VariableKind.Status, Format = ValueFormat.U1 },
            new VariableDefinition { Id = 2012, Name = "Recipe", Kind = VariableKind.Data, Format = ValueFormat.A },
        ],
        Events = [new EventDefinition { Id = 1000, Name = "StatusChanged", Reports = [new ReportSpec { Id = 2, VariableIds = [2011] }] }],
    };

    [Fact]
    public void Parse_AcceptsAValidScenario()
    {
        var result = ScenarioLoader.Parse(
            """
            { "name": "demo", "steps": [
                { "wait": "host-running" },
                { "setVariable": { "id": 2011, "value": 6 } },
                { "setVariable": { "id": 2012, "value": "R1" } },
                { "delayMs": 200 },
                { "raiseEvent": 1000 } ] }
            """,
            Definition());

        Assert.True(result.Succeeded);
        Assert.Equal(5, result.Script!.Steps.Count);
    }

    [Theory]
    [InlineData("""{ "steps": [ { } ] }""", "STEP_KIND")]
    [InlineData("""{ "steps": [ { "wait": "later" } ] }""", "UNKNOWN_WAIT")]
    [InlineData("""{ "steps": [ { "delayMs": -1 } ] }""", "INVALID_DELAY")]
    [InlineData("""{ "steps": [ { "raiseEvent": 5 } ] }""", "UNKNOWN_EVENT")]
    [InlineData("""{ "steps": [ { "setVariable": { "id": 1, "value": 1 } } ] }""", "UNKNOWN_VARIABLE")]
    [InlineData("""{ "steps": [ { "setVariable": { "id": 2011, "value": 300 } } ] }""", "INVALID_VALUE")]
    [InlineData("""{ "steps": [ { "setVariable": { "id": 2011, "value": "six" } } ] }""", "INVALID_VALUE")]
    [InlineData("not json", "INVALID_JSON")]
    public void Parse_ReportsProblems(string json, string code)
    {
        var result = ScenarioLoader.Parse(json, Definition());

        Assert.False(result.Succeeded);
        Assert.Contains(result.Issues, i => i.Code == code);
    }

    [Fact]
    public async Task Runner_AppliesStepsInOrder()
    {
        var definition = Definition();
        var (_, equipmentLink) = InMemoryLink.CreatePair();
        await using var simulator = new EquipmentSimulator(equipmentLink, definition);
        await simulator.StartAsync();
        var script = ScenarioLoader.Parse(
            """{ "steps": [ { "setVariable": { "id": 2011, "value": 6 } }, { "delayMs": 10 }, { "setVariable": { "id": 2011, "value": 4 } }, { "setVariable": { "id": 2012, "value": "R9" } } ] }""",
            definition).Script!;

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await ScenarioRunner.RunAsync(simulator, definition, script, null, cts.Token);

        Assert.Equal(SecsNode.U1(4), simulator.GetValue(2011));
        Assert.Equal(SecsNode.Ascii("R9"), simulator.GetValue(2012));
    }

    [Fact]
    public async Task Runner_WaitsUntilTheHostIsOnLine()
    {
        var definition = Definition();
        var (hostLink, equipmentLink) = InMemoryLink.CreatePair();
        await using var simulator = new EquipmentSimulator(equipmentLink, definition);
        await simulator.StartAsync();
        var script = new ScenarioScript { Steps = [new ScenarioStep { Wait = "online" }] };
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));

        var running = ScenarioRunner.RunAsync(simulator, definition, script, null, cts.Token);
        await Task.Delay(100, cts.Token);
        Assert.False(running.IsCompleted);

        _ = await hostLink.SendAsync(GemMessages.OnLineRequest(), cts.Token);
        await running;
    }
}
