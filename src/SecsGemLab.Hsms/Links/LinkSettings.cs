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
}
