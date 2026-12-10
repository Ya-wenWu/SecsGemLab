using SecsGemLab.Core.Definitions;
using SecsGemLab.Core.Gem;
using SecsGemLab.Core.Secs;
using SecsGemLab.Hsms.Host;
using SecsGemLab.Hsms.Links;

namespace SecsGemLab.Tests;

public class HostDriverTests
{
    private static readonly TimeSpan Budget = TimeSpan.FromSeconds(10);

    private static DriverDefinition Definition() => new()
    {
        Name = "Etch-01",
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
                Reports = [new ReportSpec { Id = 2, VariableIds = [2011, 2012] }],
            },
            new EventDefinition { Id = 1001, Name = "Quiet", Enabled = false },
        ],
    };

    /// <summary>A scripted equipment: answers the setup messages and records what it saw.</summary>
    private sealed class FakeEquipment(InMemoryLink link, byte commAck = 0)
    {
        public List<string> Seen { get; } = [];

        public async Task RunAsync(CancellationToken cancellationToken)
        {
            await foreach (var incoming in link.ReceiveAsync(cancellationToken))
            {
                var frame = incoming.Frame;
                lock (Seen)
                {
                    Seen.Add(frame.Name);
                }

                SecsFrame? reply = frame switch
                {
                    _ when frame.Is(1, 13) => GemMessages.EstablishCommunicationsResponse((CommAck)commAck, "ETCH", "1"),
                    _ when frame.Is(1, 17) => GemMessages.OnLineResponse(OnlineAck.Accepted),
                    _ when frame.Is(2, 33) => GemMessages.DefineReportResponse(DefineReportAck.Accepted),
                    _ when frame.Is(2, 35) => GemMessages.LinkEventReportResponse(LinkReportAck.Accepted),
                    _ when frame.Is(2, 37) => GemMessages.EnableEventsResponse(EnableEventAck.Accepted),
                    _ => null,
                };

                if (reply is not null)
                {
                    _ = await incoming.ReplyAsync(reply, cancellationToken);
                }
            }
        }
    }

    private static async Task WaitForAsync(Func<bool> condition)
    {
        using var cts = new CancellationTokenSource(Budget);
        while (!condition())
        {
            await Task.Delay(10, cts.Token);
        }
    }

    [Fact]
    public async Task Start_RunsTheSetupSequenceInOrder()
    {
        var (hostLink, equipmentLink) = InMemoryLink.CreatePair();
        var equipment = new FakeEquipment(equipmentLink);
        using var cts = new CancellationTokenSource(Budget);
        var equipmentTask = equipment.RunAsync(cts.Token);

        await using var driver = new HostDriver(hostLink, Definition());
        await driver.StartAsync();
        await WaitForAsync(() => driver.State == DriverState.Running);

        string[] seen;
        lock (equipment.Seen)
        {
            seen = [.. equipment.Seen];
        }

        Assert.Equal(
            ["S1F13", "S1F17", "S2F33", "S2F33", "S2F35", "S2F37", "S2F37"],
            seen);

        await cts.CancelAsync();
        await IgnoreCancel(equipmentTask);
    }

    [Fact]
    public async Task EventReport_IsDecodedAndAcknowledged()
    {
        var (hostLink, equipmentLink) = InMemoryLink.CreatePair();
        using var cts = new CancellationTokenSource(Budget);
        var equipmentTask = new FakeEquipment(equipmentLink).RunAsync(cts.Token);

        var received = new TaskCompletionSource<EquipmentEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var driver = new HostDriver(hostLink, Definition());
        driver.EventReceived += (_, e) => received.TrySetResult(e);
        await driver.StartAsync();
        await WaitForAsync(() => driver.State == DriverState.Running);

        var ack = await equipmentLink.SendAsync(
            GemMessages.EventReport(1, 1000, [new ReportData(2, [SecsNode.U1(3), SecsNode.Ascii("R1")])]),
            cts.Token);

        var evt = await received.Task.WaitAsync(Budget);
        Assert.Equal("StatusChanged", evt.EventName);
        Assert.Equal(SecsNode.U1(3), evt.Variables[2011]);
        Assert.Equal(SecsNode.Ascii("R1"), evt.Variables[2012]);
        Assert.NotNull(ack);
        Assert.Equal(0, GemMessages.ParseEventReportResponse(ack));

        await cts.CancelAsync();
        await IgnoreCancel(equipmentTask);
    }

    [Fact]
    public async Task EventReport_WithTheWrongFormat_IsRejectedWithAckc6One()
    {
        var (hostLink, equipmentLink) = InMemoryLink.CreatePair();
        using var cts = new CancellationTokenSource(Budget);
        var equipmentTask = new FakeEquipment(equipmentLink).RunAsync(cts.Token);

        var delivered = false;
        await using var driver = new HostDriver(hostLink, Definition());
        driver.EventReceived += (_, _) => delivered = true;
        await driver.StartAsync();
        await WaitForAsync(() => driver.State == DriverState.Running);

        var ack = await equipmentLink.SendAsync(
            GemMessages.EventReport(1, 1000, [new ReportData(2, [SecsNode.Ascii("oops"), SecsNode.Ascii("R1")])]),
            cts.Token);

        Assert.NotNull(ack);
        Assert.Equal(1, GemMessages.ParseEventReportResponse(ack));
        Assert.False(delivered);

        await cts.CancelAsync();
        await IgnoreCancel(equipmentTask);
    }

    [Fact]
    public async Task EventReport_ForAnUnknownEvent_IsRejected()
    {
        var (hostLink, equipmentLink) = InMemoryLink.CreatePair();
        using var cts = new CancellationTokenSource(Budget);
        var equipmentTask = new FakeEquipment(equipmentLink).RunAsync(cts.Token);

        await using var driver = new HostDriver(hostLink, Definition());
        await driver.StartAsync();
        await WaitForAsync(() => driver.State == DriverState.Running);

        var ack = await equipmentLink.SendAsync(GemMessages.EventReport(1, 9999, []), cts.Token);

        Assert.NotNull(ack);
        Assert.Equal(1, GemMessages.ParseEventReportResponse(ack));

        await cts.CancelAsync();
        await IgnoreCancel(equipmentTask);
    }

    [Fact]
    public async Task DeniedCommunication_RaisesSetupFailed()
    {
        var (hostLink, equipmentLink) = InMemoryLink.CreatePair();
        using var cts = new CancellationTokenSource(Budget);
        var equipmentTask = new FakeEquipment(equipmentLink, commAck: 1).RunAsync(cts.Token);

        var failed = new TaskCompletionSource<SetupFailedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var driver = new HostDriver(hostLink, Definition());
        driver.SetupFailed += (_, e) => failed.TrySetResult(e);
        await driver.StartAsync();

        var args = await failed.Task.WaitAsync(Budget);

        Assert.Equal(SetupStep.EstablishCommunications, args.Step);
        Assert.Equal(1, args.Code);
        Assert.NotEqual(DriverState.Running, driver.State);

        await cts.CancelAsync();
        await IgnoreCancel(equipmentTask);
    }

    [Fact]
    public async Task EquipmentS1F1_IsAnsweredWithS1F2()
    {
        var (hostLink, equipmentLink) = InMemoryLink.CreatePair();
        using var cts = new CancellationTokenSource(Budget);
        var equipmentTask = new FakeEquipment(equipmentLink).RunAsync(cts.Token);

        await using var driver = new HostDriver(hostLink, Definition());
        await driver.StartAsync();
        await WaitForAsync(() => driver.State == DriverState.Running);

        var reply = await equipmentLink.SendAsync(new SecsFrame(1, 1, true, SecsNode.List()), cts.Token);

        Assert.NotNull(reply);
        Assert.True(reply.Is(1, 2));

        await cts.CancelAsync();
        await IgnoreCancel(equipmentTask);
    }

    [Fact]
    public async Task ThrowingSubscriber_DoesNotStopTheDriver()
    {
        var (hostLink, equipmentLink) = InMemoryLink.CreatePair();
        using var cts = new CancellationTokenSource(Budget);
        var equipmentTask = new FakeEquipment(equipmentLink).RunAsync(cts.Token);

        await using var driver = new HostDriver(hostLink, Definition());
        driver.EventReceived += (_, _) => throw new InvalidOperationException("boom");
        await driver.StartAsync();
        await WaitForAsync(() => driver.State == DriverState.Running);

        var ack = await equipmentLink.SendAsync(
            GemMessages.EventReport(1, 1000, [new ReportData(2, [SecsNode.U1(3), SecsNode.Ascii("R1")])]),
            cts.Token);

        Assert.NotNull(ack);
        Assert.Equal(0, GemMessages.ParseEventReportResponse(ack));
        Assert.Equal(1, driver.SubscriberFailures);
        Assert.Equal(DriverState.Running, driver.State);

        await cts.CancelAsync();
        await IgnoreCancel(equipmentTask);
    }

    [Fact]
    public async Task Stop_ReturnsStopped()
    {
        var (hostLink, _) = InMemoryLink.CreatePair();
        await using var driver = new HostDriver(hostLink, Definition());
        await driver.StartAsync();

        await driver.StopAsync();

        Assert.Equal(DriverState.Stopped, driver.State);
    }

    [Fact]
    public void InvalidDefinition_IsRejectedUpFront()
    {
        var (hostLink, _) = InMemoryLink.CreatePair();

        _ = Assert.Throws<ArgumentException>(() => CreateDriver(hostLink, new DriverDefinition()));
    }

    private static HostDriver CreateDriver(ISecsLink link, DriverDefinition definition) => new(link, definition);

    private static async Task IgnoreCancel(Task task)
    {
        try
        {
            await task;
        }
        catch (OperationCanceledException)
        {
            // Expected when the test ends.
        }
    }
}
