using SecsGemLab.Core.Secs;
using SecsGemLab.Core.States;

namespace SecsGemLab.Tests;

public class E10StateControllerTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 9, 8, 0, 0, TimeSpan.Zero);

    private static E10Mapping Mapping(UnknownValuePolicy? policy = null) => new(
        1000,
        2011,
        new Dictionary<long, E10State>
        {
            [1] = E10State.Nonscheduled,
            [2] = E10State.UnscheduledDown,
            [3] = E10State.ScheduledDown,
            [4] = E10State.Engineering,
            [5] = E10State.Standby,
            [6] = E10State.Productive,
        },
        policy ?? UnknownValuePolicy.Reject);

    private static Dictionary<uint, SecsNode> Status(byte value) => new() { [2011] = SecsNode.U1(value) };

    [Fact]
    public void TutorialMapping_ProducesTheSixStates()
    {
        var controller = new E10StateController(Mapping());
        var expected = new[]
        {
            E10State.Nonscheduled,
            E10State.UnscheduledDown,
            E10State.ScheduledDown,
            E10State.Engineering,
            E10State.Standby,
            E10State.Productive,
        };

        for (byte value = 1; value <= 6; value++)
        {
            var result = controller.Apply(1000, Status(value), T0.AddSeconds(value));

            Assert.Equal(StateChangeKind.Changed, result.Kind);
            Assert.Equal(expected[value - 1], result.Current);
            Assert.Equal(expected[value - 1], controller.Current);
        }
    }

    [Fact]
    public void Reject_KeepsTheStateAndWarns()
    {
        var controller = new E10StateController(Mapping());
        _ = controller.Apply(1000, Status(6), T0);

        var result = controller.Apply(1000, Status(9), T0.AddSeconds(1));

        Assert.Equal(StateChangeKind.Rejected, result.Kind);
        Assert.Equal(E10State.Productive, controller.Current);
        Assert.NotNull(result.Message);
        Assert.Single(controller.History);
    }

    [Fact]
    public void Ignore_KeepsTheStateWithoutAWarning()
    {
        var controller = new E10StateController(Mapping(new UnknownValuePolicy(UnknownValueMode.Ignore)));
        _ = controller.Apply(1000, Status(6), T0);

        var result = controller.Apply(1000, Status(9), T0.AddSeconds(1));

        Assert.Equal(StateChangeKind.Unchanged, result.Kind);
        Assert.Null(result.Message);
        Assert.Equal(E10State.Productive, controller.Current);
    }

    [Fact]
    public void Fallback_SetsTheNamedState()
    {
        var controller = new E10StateController(Mapping(new UnknownValuePolicy(UnknownValueMode.Fallback, E10State.Standby)));
        _ = controller.Apply(1000, Status(6), T0);

        var result = controller.Apply(1000, Status(9), T0.AddSeconds(1));

        Assert.Equal(StateChangeKind.Changed, result.Kind);
        Assert.Equal(E10State.Standby, controller.Current);
    }

    [Fact]
    public void SameStateTwice_IsUnchangedAndAddsNoHistory()
    {
        var controller = new E10StateController(Mapping());

        var first = controller.Apply(1000, Status(6), T0);
        var second = controller.Apply(1000, Status(6), T0.AddSeconds(5));

        Assert.Equal(StateChangeKind.Changed, first.Kind);
        Assert.Equal(StateChangeKind.Unchanged, second.Kind);
        var entry = Assert.Single(controller.History);
        Assert.Equal(E10State.Productive, entry.State);
        Assert.Equal(T0, entry.Since);
    }

    [Fact]
    public void OtherEvents_AreIgnored()
    {
        var controller = new E10StateController(Mapping());

        var result = controller.Apply(2000, Status(6), T0);

        Assert.Equal(StateChangeKind.Unchanged, result.Kind);
        Assert.Null(controller.Current);
        Assert.Empty(controller.History);
    }

    [Fact]
    public void Durations_AreDerivedFromEventTimes()
    {
        var controller = new E10StateController(Mapping());
        _ = controller.Apply(1000, Status(6), T0);
        _ = controller.Apply(1000, Status(5), T0.AddSeconds(90));

        var durations = controller.Durations(T0.AddSeconds(120));

        Assert.Equal(TimeSpan.FromSeconds(90), durations[E10State.Productive]);
        Assert.Equal(TimeSpan.FromSeconds(30), durations[E10State.Standby]);
    }

    [Fact]
    public void Durations_AddUpRepeatedVisitsToTheSameState()
    {
        var controller = new E10StateController(Mapping());
        _ = controller.Apply(1000, Status(6), T0);
        _ = controller.Apply(1000, Status(5), T0.AddSeconds(10));
        _ = controller.Apply(1000, Status(6), T0.AddSeconds(20));

        var durations = controller.Durations(T0.AddSeconds(50));

        Assert.Equal(TimeSpan.FromSeconds(40), durations[E10State.Productive]);
        Assert.Equal(TimeSpan.FromSeconds(10), durations[E10State.Standby]);
    }

    [Fact]
    public void History_IsABoundedRingBuffer()
    {
        var controller = new E10StateController(Mapping(), historyCapacity: 3);

        for (byte i = 0; i < 6; i++)
        {
            _ = controller.Apply(1000, Status((byte)((i % 2) + 5)), T0.AddSeconds(i));
        }

        var history = controller.History;
        Assert.Equal(3, history.Count);
        Assert.Equal(T0.AddSeconds(3), history[0].Since);
        Assert.Equal(T0.AddSeconds(5), history[2].Since);
    }

    [Fact]
    public void MissingOrWrongTypedVariable_IsRejected()
    {
        var controller = new E10StateController(Mapping());

        var missing = controller.Apply(1000, new Dictionary<uint, SecsNode>(), T0);
        var text = controller.Apply(1000, new Dictionary<uint, SecsNode> { [2011] = SecsNode.Ascii("6") }, T0);
        var two = controller.Apply(1000, new Dictionary<uint, SecsNode> { [2011] = SecsNode.U1(1, 2) }, T0);

        Assert.All([missing, text, two], r => Assert.Equal(StateChangeKind.Rejected, r.Kind));
        Assert.Null(controller.Current);
    }

    [Fact]
    public void Sink_ReceivesEveryChangeButNotRepeats()
    {
        var sink = new InMemoryStateSink();
        var controller = new E10StateController(Mapping(), sinks: [sink]);

        _ = controller.Apply(1000, Status(6), T0);
        _ = controller.Apply(1000, Status(6), T0.AddSeconds(1));
        _ = controller.Apply(1000, Status(5), T0.AddSeconds(2));

        Assert.Equal(2, sink.Changes.Count);
        Assert.Null(sink.Changes[0].Previous);
        Assert.Equal(E10State.Productive, sink.Changes[1].Previous);
        Assert.Equal(E10State.Standby, sink.Changes[1].Current);
    }

    [Fact]
    public void ThrowingSink_DoesNotStopTheController()
    {
        var good = new InMemoryStateSink();
        var controller = new E10StateController(Mapping(), sinks: [new ThrowingSink(), good]);

        var result = controller.Apply(1000, Status(6), T0);

        Assert.Equal(StateChangeKind.Changed, result.Kind);
        Assert.Single(good.Changes);
        Assert.Equal(1, controller.SinkFailures);
    }

    [Theory]
    [InlineData("Reject", "Reject")]
    [InlineData("Ignore", "Ignore")]
    [InlineData("Fallback:Standby", "Fallback")]
    [InlineData(null, "Reject")]
    public void Policy_ParsesTheDocumentedForms(string? text, string mode)
    {
        Assert.True(UnknownValuePolicy.TryParse(text, out var policy));
        Assert.Equal(mode, policy.Mode.ToString());
    }

    [Theory]
    [InlineData("Fallback:")]
    [InlineData("Fallback:Nope")]
    [InlineData("fallback:Standby")]
    [InlineData("Drop")]
    public void Policy_RejectsOtherText(string text)
    {
        Assert.False(UnknownValuePolicy.TryParse(text, out _));
    }

    private sealed class ThrowingSink : IStateSink
    {
        public void OnStateChanged(StateChange change) => throw new InvalidOperationException($"boom {change.Current}");
    }
}

public class E10MappingLoaderTests
{
    [Fact]
    public async Task SampleFile_LoadsAndMapsAllSixStates()
    {
        var result = await E10MappingLoader.LoadFileAsync(RepositoryRoot.Combine("samples/etch-01.e10-mapping.json"), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(1000u, result.Mapping!.EventId);
        Assert.Equal(2011u, result.Mapping.VariableId);
        Assert.Equal(6, result.Mapping.Map.Count);
        Assert.Equal(E10State.Productive, result.Mapping.Map[6]);
        Assert.Equal(UnknownValueMode.Reject, result.Mapping.OnUnknown.Mode);
    }

    [Theory]
    [InlineData("""{ "event": 0, "variable": 2011, "map": { "1": "Standby" } }""", "INVALID_ID")]
    [InlineData("""{ "event": 1000, "variable": 0, "map": { "1": "Standby" } }""", "INVALID_ID")]
    [InlineData("""{ "event": 1000, "variable": 2011, "map": {} }""", "EMPTY_MAP")]
    [InlineData("""{ "event": 1000, "variable": 2011, "map": { "one": "Standby" } }""", "INVALID_KEY")]
    [InlineData("""{ "event": 1000, "variable": 2011, "map": { "1": "Standby" }, "onUnknown": "Explode" }""", "INVALID_POLICY")]
    [InlineData("""{ "event": 1000, "variable": 2011, "map": { "1": "Sleeping" } }""", "INVALID_JSON")]
    [InlineData("not json", "INVALID_JSON")]
    public void Parse_ReportsProblems(string json, string code)
    {
        var result = E10MappingLoader.Parse(json);

        Assert.False(result.Succeeded);
        Assert.Contains(result.Issues, i => i.Code == code);
    }

    [Fact]
    public async Task MissingFile_IsReportedNotThrown()
    {
        var result = await E10MappingLoader.LoadFileAsync(RepositoryRoot.Combine("samples/nope.json"), CancellationToken.None);

        Assert.Contains(result.Issues, i => i.Code == "FILE_NOT_FOUND");
    }
}
