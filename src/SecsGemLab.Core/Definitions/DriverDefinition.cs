namespace SecsGemLab.Core.Definitions;

internal enum VariableKind
{
    Status,
    Data,
    Constant,
}

/// <summary>SECS-II item formats a variable may use.</summary>
internal enum ValueFormat
{
    A,
    B,
    Boolean,
    I1,
    I2,
    I4,
    I8,
    U1,
    U2,
    U4,
    U8,
    F4,
    F8,
}

internal enum ConnectionMode
{
    Active,
    Passive,
}

/// <summary>A status variable, data variable or equipment constant the equipment exposes (an SVID, DVID or ECID).</summary>
internal sealed record VariableDefinition
{
    public uint Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string? Description { get; init; }

    public VariableKind Kind { get; init; }

    public ValueFormat Format { get; init; }

    public bool Readable { get; init; } = true;

    public bool Writable { get; init; }
}

/// <summary>A report: an ID and the variables it carries. The order of the variables is significant.</summary>
internal sealed record ReportSpec
{
    public uint Id { get; init; }

    public IReadOnlyList<uint> VariableIds { get; init; } = [];
}

/// <summary>A collection event (a CEID) and the reports that are sent with it.</summary>
internal sealed record EventDefinition
{
    public uint Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string? Description { get; init; }

    public bool Enabled { get; init; } = true;

    public bool IsAlarm { get; init; }

    public IReadOnlyList<ReportSpec> Reports { get; init; } = [];
}

/// <summary>Timer values in whole seconds, converted to <c>HsmsTimeouts</c> on use.</summary>
internal sealed record TimeoutSettings
{
    public int T3ReplySeconds { get; init; } = 45;

    public int T5ConnectSeparationSeconds { get; init; } = 10;

    public int T6ControlTransactionSeconds { get; init; } = 5;

    public int T7NotSelectedSeconds { get; init; } = 10;

    public int T8IntercharacterSeconds { get; init; } = 5;
}

internal sealed record CommunicationSettings
{
    public ConnectionMode Mode { get; init; } = ConnectionMode.Active;

    public string Address { get; init; } = "127.0.0.1";

    public int Port { get; init; } = 5000;

    public ushort DeviceId { get; init; }

    public int LinkTestIntervalSeconds { get; init; } = 60;

    public TimeoutSettings Timeouts { get; init; } = new();
}

/// <summary>Everything the host, the simulator and the UI need to know about one equipment interface.</summary>
internal sealed record DriverDefinition
{
    public string Name { get; init; } = string.Empty;

    public string Version { get; init; } = "1.0.0";

    public CommunicationSettings Communication { get; init; } = new();

    public IReadOnlyList<VariableDefinition> Variables { get; init; } = [];

    public IReadOnlyList<EventDefinition> Events { get; init; } = [];
}
