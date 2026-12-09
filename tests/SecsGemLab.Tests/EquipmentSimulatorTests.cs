using SecsGemLab.Core.Definitions;
using SecsGemLab.Core.Gem;
using SecsGemLab.Core.Secs;
using SecsGemLab.Hsms.Host;
using SecsGemLab.Hsms.Links;
using SecsGemLab.Simulator;

namespace SecsGemLab.Tests;

public class EquipmentSimulatorTests
{
    private static readonly TimeSpan Budget = TimeSpan.FromSeconds(10);

    private static DriverDefinition Definition() => new()
    {
        Name = "Etch-01",
        Version = "1.0",
        Variables =
        [
            new VariableDefinition { Id = 2011, Name = "Status", Kind = VariableKind.Status, Format = ValueFormat.U1 },
            new VariableDefinition { Id = 2012, Name = "Recipe", Kind = VariableKind.Data, Format = ValueFormat.A },
        ],
        Events =
        [
            new EventDefinition
            {
                Id = 1000,
                Name = "StatusChanged",
                Reports = [new ReportSpec { Id = 2, VariableIds = [2011] }],
            },
        ],
    };

    private sealed class Rig : IAsyncDisposable
    {
        private Rig(InMemoryLink host, InMemoryLink equipment, EquipmentSimulator simulator)
        {
            Host = host;
            Equipment = equipment;
            Simulator = simulator;
        }

        public InMemoryLink Host { get; }

        public InMemoryLink Equipment { get; }

        public EquipmentSimulator Simulator { get; }

        public CancellationToken Token { get; } = new CancellationTokenSource(Budget).Token;

        public static async Task<Rig> StartAsync()
        {
            var (host, equipment) = InMemoryLink.CreatePair();
            var simulator = new EquipmentSimulator(equipment, Definition(), closeConnection: equipment.Disconnect);
            await simulator.StartAsync();
            return new Rig(host, equipment, simulator);
        }

        public async Task<SecsFrame> AskAsync(SecsFrame request)
        {
            var reply = await Host.SendAsync(request, Token);
            return reply ?? throw new InvalidOperationException("No reply.");
        }

        public async ValueTask DisposeAsync()
        {
            await Simulator.DisposeAsync();
            await Host.DisposeAsync();
        }
    }

    [Fact]
    public async Task S1F13_IsAnsweredWithCommAckZeroAndIdentity()
    {
        await using var rig = await Rig.StartAsync();

        var reply = GemMessages.ParseEstablishCommunicationsResponse(await rig.AskAsync(GemMessages.EstablishCommunicationsRequest()));

        Assert.Equal(0, reply.Code);
        Assert.Equal("Etch-01", reply.Mdln);
        Assert.Equal("1.0", reply.SoftRev);
    }

    [Fact]
    public async Task S1F17_AcceptsOnceThenReportsAlreadyOnLine()
    {
        await using var rig = await Rig.StartAsync();

        var first = GemMessages.ParseOnLineResponse(await rig.AskAsync(GemMessages.OnLineRequest()));
        var second = GemMessages.ParseOnLineResponse(await rig.AskAsync(GemMessages.OnLineRequest()));

        Assert.Equal((byte)OnlineAck.Accepted, first);
        Assert.Equal((byte)OnlineAck.AlreadyOnline, second);
        Assert.True(rig.Simulator.IsOnLine);
    }

    [Fact]
    public async Task ReportConfiguration_FollowsTheRegistryRules()
    {
        await using var rig = await Rig.StartAsync();

        var unknownVariable = GemMessages.ParseDefineReportResponse(
            await rig.AskAsync(GemMessages.DefineReport(1, [new ReportDefinition(5, [9999u])])));
        var define = GemMessages.ParseDefineReportResponse(
            await rig.AskAsync(GemMessages.DefineReport(1, [new ReportDefinition(5, [2011u])])));
        var linkUnknownReport = GemMessages.ParseLinkEventReportResponse(
            await rig.AskAsync(GemMessages.LinkEventReport(2, [new EventLink(1000, [77u])])));
        var link = GemMessages.ParseLinkEventReportResponse(
            await rig.AskAsync(GemMessages.LinkEventReport(2, [new EventLink(1000, [5u])])));
        var enableUnknown = GemMessages.ParseEnableEventsResponse(
            await rig.AskAsync(GemMessages.EnableEvents(true, [4242u])));
        var enable = GemMessages.ParseEnableEventsResponse(
            await rig.AskAsync(GemMessages.EnableEvents(true, [1000u])));

        Assert.Equal((byte)DefineReportAck.VariableNotFound, unknownVariable);
        Assert.Equal((byte)DefineReportAck.Accepted, define);
        Assert.Equal((byte)LinkReportAck.ReportNotFound, linkUnknownReport);
        Assert.Equal((byte)LinkReportAck.Accepted, link);
        Assert.Equal((byte)EnableEventAck.EventNotFound, enableUnknown);
        Assert.Equal((byte)EnableEventAck.Accepted, enable);
        Assert.True(rig.Simulator.IsHostConfigured);
    }

    [Fact]
    public async Task UnsupportedMessage_IsAnsweredWithAbort()
    {
        await using var rig = await Rig.StartAsync();

        var reply = await rig.AskAsync(new SecsFrame(7, 1, true, SecsNode.List()));

        Assert.True(reply.Is(7, 0));
    }

    [Fact]
    public async Task SetVariable_BeforeTheHostConfiguredAnything_SendsNothing()
    {
        await using var rig = await Rig.StartAsync();
        var received = 0;
        rig.Simulator.MessageTraced += (_, e) =>
        {
            if (e.Direction == TraceDirection.Sent && e.Frame.Is(6, 11))
            {
                received++;
            }
        };

        var sent = await rig.Simulator.SetVariableAsync(2011, SecsNode.U1(6), rig.Token);

        Assert.Equal(0, sent);
        Assert.Equal(0, received);
        Assert.Equal(SecsNode.U1(6), rig.Simulator.GetValue(2011));
    }

    [Fact]
    public async Task SetVariable_AfterDefineLinkEnable_SendsTheLinkedReportAndWaitsForS6F12()
    {
        await using var rig = await Rig.StartAsync();
        var incoming = rig.Host.ReceiveAsync(rig.Token).GetAsyncEnumerator(rig.Token);

        _ = await rig.AskAsync(GemMessages.DefineReport(1, [new ReportDefinition(5, [2011u])]));
        _ = await rig.AskAsync(GemMessages.LinkEventReport(2, [new EventLink(1000, [5u])]));
        _ = await rig.AskAsync(GemMessages.EnableEvents(true, [1000u]));

        var sending = rig.Simulator.SetVariableAsync(2011, SecsNode.U1(4), rig.Token);
        Assert.True(await incoming.MoveNextAsync());
        var message = incoming.Current;
        var report = GemMessages.ParseEventReport(message.Frame);
        _ = await message.ReplyAsync(GemMessages.EventReportResponse(0), rig.Token);

        Assert.Equal(1, await sending);
        Assert.Equal(1000u, report.EventId);
        Assert.Equal(SecsNode.U1(4), Assert.Single(Assert.Single(report.Reports).Values));
        await incoming.DisposeAsync();
    }

    [Fact]
    public async Task SetVariable_WithTheWrongFormat_IsRejected()
    {
        await using var rig = await Rig.StartAsync();

        _ = await Assert.ThrowsAsync<ArgumentException>(() => rig.Simulator.SetVariableAsync(2011, SecsNode.Ascii("x"), rig.Token));
        _ = await Assert.ThrowsAsync<ArgumentException>(() => rig.Simulator.SetVariableAsync(1, SecsNode.U1(1), rig.Token));
    }

    [Fact]
    public async Task RejectSetupFault_ChangesTheAckAndHasNoEffect()
    {
        await using var rig = await Rig.StartAsync();
        rig.Simulator.InjectFault(new RejectSetupFault(SetupStep.EstablishCommunications, 1));
        rig.Simulator.InjectFault(new RejectSetupFault(SetupStep.RequestOnLine, 1));

        var comm = GemMessages.ParseEstablishCommunicationsResponse(await rig.AskAsync(GemMessages.EstablishCommunicationsRequest()));
        var online = GemMessages.ParseOnLineResponse(await rig.AskAsync(GemMessages.OnLineRequest()));

        Assert.Equal(1, comm.Code);
        Assert.Equal(1, online);
        Assert.False(rig.Simulator.IsOnLine);

        rig.Simulator.InjectFault(new ClearFaultsFault());
        Assert.Equal(0, GemMessages.ParseEstablishCommunicationsResponse(await rig.AskAsync(GemMessages.EstablishCommunicationsRequest())).Code);
    }

    [Fact]
    public async Task DropNextReplyFault_LeavesOneRequestUnansweredThenRecovers()
    {
        await using var rig = await Rig.StartAsync();
        rig.Simulator.InjectFault(new DropNextReplyFault("S1F17"));
        using var shortToken = CancellationTokenSource.CreateLinkedTokenSource(rig.Token);
        shortToken.CancelAfter(TimeSpan.FromMilliseconds(300));

        _ = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => rig.Host.SendAsync(GemMessages.OnLineRequest(), shortToken.Token));
        var second = GemMessages.ParseOnLineResponse(await rig.AskAsync(GemMessages.OnLineRequest()));

        Assert.Equal((byte)OnlineAck.AlreadyOnline, second);
    }

    [Fact]
    public async Task MalformedEventReportFault_SendsABrokenS6F11Once()
    {
        await using var rig = await Rig.StartAsync();
        var incoming = rig.Host.ReceiveAsync(rig.Token).GetAsyncEnumerator(rig.Token);
        _ = await rig.AskAsync(GemMessages.DefineReport(1, [new ReportDefinition(5, [2011u])]));
        _ = await rig.AskAsync(GemMessages.LinkEventReport(2, [new EventLink(1000, [5u])]));
        _ = await rig.AskAsync(GemMessages.EnableEvents(true, [1000u]));
        rig.Simulator.InjectFault(new MalformedEventReportFault());

        var sending = rig.Simulator.RaiseEventAsync(1000, rig.Token);
        Assert.True(await incoming.MoveNextAsync());
        _ = Assert.Throws<SecsFormatException>(() => GemMessages.ParseEventReport(incoming.Current.Frame));
        _ = await incoming.Current.ReplyAsync(GemMessages.EventReportResponse(1), rig.Token);

        Assert.False(await sending);
        await incoming.DisposeAsync();
    }

    [Fact]
    public async Task CloseConnectionFault_ClearsTheSelectedState()
    {
        await using var rig = await Rig.StartAsync();
        Assert.Equal(SimulatorState.Selected, rig.Simulator.State);

        rig.Simulator.InjectFault(new CloseConnectionFault());

        Assert.Equal(SimulatorState.Listening, rig.Simulator.State);
    }

    [Fact]
    public void ListenTcp_RefusesNonLoopbackUnlessAllowed()
    {
        _ = Assert.Throws<ArgumentException>(() => EquipmentSimulator.ListenTcp(Definition(), "0.0.0.0"));
        _ = Assert.Throws<ArgumentException>(() => EquipmentSimulator.ListenTcp(Definition(), "not-an-address"));
    }

    [Fact]
    public async Task HostDriver_ReachesRunningAgainstTheSimulatorAndReceivesItsEvents()
    {
        var (hostLink, equipmentLink) = InMemoryLink.CreatePair();
        await using var simulator = new EquipmentSimulator(equipmentLink, Definition());
        await simulator.StartAsync();

        var received = new TaskCompletionSource<EquipmentEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var driver = new HostDriver(hostLink, Definition());
        driver.EventReceived += (_, e) => received.TrySetResult(e);
        await driver.StartAsync();

        using var cts = new CancellationTokenSource(Budget);
        while (driver.State != DriverState.Running)
        {
            await Task.Delay(10, cts.Token);
        }

        Assert.Equal(1, await simulator.SetVariableAsync(2011, SecsNode.U1(5), cts.Token));

        var evt = await received.Task.WaitAsync(Budget);
        Assert.Equal("StatusChanged", evt.EventName);
        Assert.Equal(SecsNode.U1(5), evt.Variables[2011]);
    }
}
