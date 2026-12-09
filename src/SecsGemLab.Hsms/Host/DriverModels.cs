using System.Diagnostics.CodeAnalysis;
using SecsGemLab.Core.Secs;

namespace SecsGemLab.Hsms.Host;

internal enum DriverState
{
    Stopped,
    Connecting,
    EstablishingCommunications,
    RequestingOnLine,
    ConfiguringReports,
    Running,
}

/// <summary>The step of the setup sequence that a failure refers to.</summary>
internal enum SetupStep
{
    EstablishCommunications,
    RequestOnLine,
    DefineReport,
    LinkReport,
    EnableEvent,
}

internal enum TraceDirection
{
    Sent,
    Received,
}

internal sealed class DriverStateChangedEventArgs(DriverState previous, DriverState current) : EventArgs
{
    public DriverState Previous { get; } = previous;

    public DriverState Current { get; } = current;
}

/// <summary>Setup stopped at <see cref="Step"/>. <see cref="Code"/> is the acknowledge code, or -1 when there was none (timeout, bad reply).</summary>
internal sealed class SetupFailedEventArgs(SetupStep step, int code, string message) : EventArgs
{
    public SetupStep Step { get; } = step;

    public int Code { get; } = code;

    public string Message { get; } = message;
}

/// <summary>A decoded collection event: the variables are keyed by variable ID.</summary>
internal sealed class EquipmentEventArgs(
    uint eventId,
    string eventName,
    uint dataId,
    DateTimeOffset receivedAt,
    IReadOnlyDictionary<uint, SecsNode> variables) : EventArgs
{
    public uint EventId { get; } = eventId;

    public string EventName { get; } = eventName;

    public uint DataId { get; } = dataId;

    public DateTimeOffset ReceivedAt { get; } = receivedAt;

    public IReadOnlyDictionary<uint, SecsNode> Variables { get; } = variables;
}

internal sealed class SecsTraceEventArgs(DateTimeOffset time, TraceDirection direction, SecsFrame frame) : EventArgs
{
    public DateTimeOffset Time { get; } = time;

    public TraceDirection Direction { get; } = direction;

    public SecsFrame Frame { get; } = frame;

    public string Sml => Core.Secs.Sml.Format(Frame);
}

/// <summary>Something the driver tolerated but an operator should know, such as an event it could not decode.</summary>
internal sealed class DriverWarningEventArgs(string message) : EventArgs
{
    public string Message { get; } = message;
}

[SuppressMessage(
    "Design",
    "CA1064:Exceptions should be public",
    Justification = "The solution shares types through InternalsVisibleTo; the exception never crosses a public API.")]
internal sealed class SetupException : Exception
{
    public SetupException()
    {
    }

    public SetupException(string message)
        : base(message)
    {
    }

    public SetupException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public SetupException(SetupStep step, int code, string message)
        : base(message)
    {
        Step = step;
        Code = code;
    }

    public SetupStep Step { get; }

    public int Code { get; }
}
