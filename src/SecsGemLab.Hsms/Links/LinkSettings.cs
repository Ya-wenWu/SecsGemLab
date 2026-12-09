using SecsGemLab.Core.Definitions;
using SecsGemLab.Core.Gem;

namespace SecsGemLab.Hsms.Links;

/// <summary>What is needed to open an HSMS connection.</summary>
internal sealed record LinkSettings
{
    /// <summary>True for the host side (connects); false for the equipment side (listens).</summary>
    public bool IsActive { get; init; } = true;

    public string Address { get; init; } = "127.0.0.1";

    public int Port { get; init; } = 5000;

    public ushort DeviceId { get; init; }

    public HsmsTimeouts Timeouts { get; init; } = new();

    /// <summary>Seconds between link test messages; 0 turns them off.</summary>
    public int LinkTestIntervalSeconds { get; init; } = 60;

    /// <summary>Takes address, port, device ID and timers from a driver definition.</summary>
    public static LinkSettings FromDefinition(DriverDefinition definition, bool isActive)
    {
        ArgumentNullException.ThrowIfNull(definition);

        var c = definition.Communication;
        var t = c.Timeouts;
        return new LinkSettings
        {
            IsActive = isActive,
            Address = c.Address,
            Port = c.Port,
            DeviceId = c.DeviceId,
            LinkTestIntervalSeconds = c.LinkTestIntervalSeconds,
            Timeouts = new HsmsTimeouts
            {
                T3Reply = TimeSpan.FromSeconds(t.T3ReplySeconds),
                T5ConnectSeparation = TimeSpan.FromSeconds(t.T5ConnectSeparationSeconds),
                T6ControlTransaction = TimeSpan.FromSeconds(t.T6ControlTransactionSeconds),
                T7NotSelected = TimeSpan.FromSeconds(t.T7NotSelectedSeconds),
                T8NetworkIntercharacter = TimeSpan.FromSeconds(t.T8IntercharacterSeconds),
            },
        };
    }
}
