using SecsGemLab.Core.Definitions;
using SecsGemLab.Core.Secs;
using SecsGemLab.Hsms.Host;
using SecsGemLab.Hsms.Links;
using SecsGemLab.Simulator;

namespace SecsGemLab.IntegrationTests;

/// <summary>
/// The primary acceptance test: the host driver and the simulator talk HSMS over a real TCP socket
/// (Secs4Net on both ends), with no in-memory shortcuts.
/// </summary>
public sealed class TcpEndToEndTests
{
    private static readonly TimeSpan Budget = TimeSpan.FromSeconds(40);

    private static DriverDefinition Definition() => new()
    {
        Name = "Etch-01",
        Variables =
        [
            new VariableDefinition { Id = 2011, Name = "Status", Kind = VariableKind.Status, Format = ValueFormat.U1 },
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

    [Fact]
    public async Task Host_SetsUpOverTcp_AndReceivesAnEventFromTheSimulator()
    {
        var definition = Definition();
        await using var simulator = EquipmentSimulator.ListenTcp(definition);
        await simulator.StartAsync();

        var settings = LinkSettings.FromDefinition(definition, isActive: true) with { Address = "127.0.0.1", Port = simulator.Port };
        await using var link = Secs4NetLink.Start(settings);
        await using var driver = new HostDriver(link, definition);

        var received = new TaskCompletionSource<EquipmentEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        driver.EventReceived += (_, e) => received.TrySetResult(e);
        await driver.StartAsync();

        using var cts = new CancellationTokenSource(Budget);
        while (driver.State != DriverState.Running || !simulator.IsHostConfigured)
        {
            await Task.Delay(50, cts.Token);
        }

        Assert.True(simulator.IsOnLine);
        Assert.Equal(1, await simulator.SetVariableAsync(2011, SecsNode.U1(6), cts.Token));

        var evt = await received.Task.WaitAsync(Budget);
        Assert.Equal(1000u, evt.EventId);
        Assert.Equal(SecsNode.U1(6), evt.Variables[2011]);
    }
}
