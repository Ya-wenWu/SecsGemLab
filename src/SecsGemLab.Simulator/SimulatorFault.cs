using SecsGemLab.Hsms.Host;

namespace SecsGemLab.Simulator;

/// <summary>A deliberate misbehaviour, used to exercise the host driver's error paths.</summary>
internal abstract record SimulatorFault;

/// <summary>Handles the next message with this name (for example "S2F37") but never answers it, so the host runs into T3.</summary>
internal sealed record DropNextReplyFault(string MessageName) : SimulatorFault;

/// <summary>Waits before every reply until <see cref="ClearFaultsFault"/> is injected.</summary>
internal sealed record DelayRepliesFault(TimeSpan Delay) : SimulatorFault;

/// <summary>Answers one setup step with <paramref name="Code"/> instead of accepting it. The request has no effect.</summary>
internal sealed record RejectSetupFault(SetupStep Step, byte Code) : SimulatorFault;

/// <summary>The next S6F11 the simulator sends has a body that is not a valid event report.</summary>
internal sealed record MalformedEventReportFault : SimulatorFault;

/// <summary>Drops the connection once. Only available when the simulator was given a way to close it.</summary>
internal sealed record CloseConnectionFault : SimulatorFault;

/// <summary>Removes every delay and rejection that is still active.</summary>
internal sealed record ClearFaultsFault : SimulatorFault;
