using System.Net;
using System.Net.Sockets;
using SecsGemLab.Core.Definitions;
using SecsGemLab.Core.Gem;
using SecsGemLab.Core.Secs;
using SecsGemLab.Hsms.Host;
using SecsGemLab.Hsms.Links;

namespace SecsGemLab.Simulator;

internal enum SimulatorState
{
    Stopped,
    Listening,
    Selected,
    OnLine,
    Reporting,
}

/// <summary>
/// A GEM equipment that listens for a host. It keeps the same report registry rules as real equipment:
/// an event is only sent after the host has defined its reports, linked them to the event and enabled it.
/// </summary>
internal sealed class EquipmentSimulator : IAsyncDisposable
{
    private readonly ISecsLink _link;
    private readonly DriverDefinition _definition;
    private readonly TimeProvider _time;
    private readonly Action? _closeConnection;
    private readonly ReportRegistry _registry;
    private readonly Dictionary<uint, VariableDefinition> _variables;
    private readonly Dictionary<uint, SecsNode> _values;
    private readonly List<SimulatorFault> _faults = [];
    private readonly object _gate = new();
    private readonly CancellationTokenSource _stop = new();

    private Task? _runTask;
    private long _dataId;
    private bool _onLine;
    private bool _configured;
    private int _sending;

    public EquipmentSimulator(
        ISecsLink link,
        DriverDefinition definition,
        TimeProvider? timeProvider = null,
        Action? closeConnection = null,
        int port = 0)
    {
        ArgumentNullException.ThrowIfNull(link);
        ArgumentNullException.ThrowIfNull(definition);

        var issues = DriverDefinitionValidator.Validate(definition);
        if (issues.Count > 0)
        {
            throw new ArgumentException($"The driver definition is invalid: {issues[0].Path} {issues[0].Code}.", nameof(definition));
        }

        _link = link;
        _definition = definition;
        _time = timeProvider ?? TimeProvider.System;
        _closeConnection = closeConnection;
        Port = port;
        _variables = definition.Variables.ToDictionary(v => v.Id);
        _values = definition.Variables.ToDictionary(v => v.Id, v => DefaultValue(v.Format));
        _registry = new ReportRegistry(_variables.Keys, definition.Events.Select(e => e.Id));
    }

    public event EventHandler<SecsTraceEventArgs>? MessageTraced;

    /// <summary>The TCP port in use; 0 when the simulator runs over an in-memory link.</summary>
    public int Port { get; }

    /// <summary>True once the host has asked for ON-LINE and been accepted.</summary>
    public bool IsOnLine
    {
        get
        {
            lock (_gate)
            {
                return _onLine;
            }
        }
    }

    /// <summary>True once the host has enabled at least one event, which is the last step of its setup.</summary>
    public bool IsHostConfigured
    {
        get
        {
            lock (_gate)
            {
                return _configured;
            }
        }
    }

    public SimulatorState State
    {
        get
        {
            if (_runTask is null)
            {
                return SimulatorState.Stopped;
            }

            if (!_link.IsSelected)
            {
                return SimulatorState.Listening;
            }

            if (Volatile.Read(ref _sending) > 0)
            {
                return SimulatorState.Reporting;
            }

            return IsOnLine ? SimulatorState.OnLine : SimulatorState.Selected;
        }
    }

    /// <summary>Listens for a host on a real TCP port. Port 0 picks a free one.</summary>
    /// <param name="allowNonLoopback">Binding beyond the local machine has to be asked for explicitly.</param>
    public static EquipmentSimulator ListenTcp(
        DriverDefinition definition,
        string address = "127.0.0.1",
        int port = 0,
        bool allowNonLoopback = false,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(definition);

        if (!IPAddress.TryParse(address, out var ip))
        {
            throw new ArgumentException("The address is not an IP address.", nameof(address));
        }

        if (!IPAddress.IsLoopback(ip) && !allowNonLoopback)
        {
            throw new ArgumentException("Listening beyond the loopback interface needs allowNonLoopback.", nameof(address));
        }

        var chosen = port == 0 ? FindFreePort(ip) : port;
        var settings = LinkSettings.FromDefinition(definition, isActive: false) with { Address = address, Port = chosen };
        return new EquipmentSimulator(Secs4NetLink.Start(settings), definition, timeProvider, port: chosen);
    }

    public Task StartAsync()
    {
        if (_runTask is not null)
        {
            throw new InvalidOperationException("The simulator is already started.");
        }

        _runTask = Task.Run(() => ReceiveLoopAsync(_stop.Token));
        return Task.CompletedTask;
    }

    public SecsNode GetValue(uint variableId)
    {
        lock (_gate)
        {
            return _values.TryGetValue(variableId, out var value)
                ? value
                : throw new ArgumentException($"Variable {variableId} is not in the definition.", nameof(variableId));
        }
    }

    /// <summary>
    /// Changes a variable. Every event whose reports contain it is then raised, which sends an S6F11
    /// only if the host has configured that event.
    /// </summary>
    /// <returns>The number of S6F11 messages that were sent and acknowledged.</returns>
    public async Task<int> SetVariableAsync(uint variableId, SecsNode value, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(value);

        if (!_variables.TryGetValue(variableId, out var variable))
        {
            throw new ArgumentException($"Variable {variableId} is not in the definition.", nameof(variableId));
        }

        if (value.IsList || value.Format != variable.Format)
        {
            throw new ArgumentException($"Variable {variableId} ({variable.Name}) must be {variable.Format}.", nameof(value));
        }

        lock (_gate)
        {
            _values[variableId] = value;
        }

        var sent = 0;
        foreach (var evt in _definition.Events.Where(e => e.Reports.Any(r => r.VariableIds.Contains(variableId))))
        {
            if (await RaiseEventAsync(evt.Id, cancellationToken).ConfigureAwait(false))
            {
                sent++;
            }
        }

        return sent;
    }

    /// <summary>Sends the event if it is enabled and a host is connected. Returns whether the host acknowledged it.</summary>
    public async Task<bool> RaiseEventAsync(uint eventId, CancellationToken cancellationToken)
    {
        if (_definition.Events.All(e => e.Id != eventId))
        {
            throw new ArgumentException($"Event {eventId} is not in the definition.", nameof(eventId));
        }

        SecsFrame frame;
        lock (_gate)
        {
            if (!_registry.IsEnabled(eventId) || !_link.IsSelected)
            {
                return false;
            }

            frame = TakeFault<MalformedEventReportFault>() is not null
                ? new SecsFrame(6, 11, true, SecsNode.List(SecsNode.Ascii("malformed")))
                : GemMessages.EventReport(NextDataId(), eventId, [.. _registry.GetReportsFor(eventId).Select(ToReportData)]);
        }

        _ = Interlocked.Increment(ref _sending);
        try
        {
            Trace(TraceDirection.Sent, frame);
            var reply = await _link.SendAsync(frame, cancellationToken).ConfigureAwait(false);
            if (reply is null)
            {
                return false;
            }

            Trace(TraceDirection.Received, reply);
            return GemMessages.ParseEventReportResponse(reply) == 0;
        }
        catch (Exception ex) when (ex is LinkException or SecsFormatException)
        {
            return false;
        }
        finally
        {
            _ = Interlocked.Decrement(ref _sending);
        }
    }

    public void InjectFault(SimulatorFault fault)
    {
        ArgumentNullException.ThrowIfNull(fault);

        switch (fault)
        {
            case ClearFaultsFault:
                lock (_gate)
                {
                    _faults.Clear();
                }

                break;
            case CloseConnectionFault:
                (_closeConnection ?? throw new InvalidOperationException("This simulator cannot close its connection."))();
                break;
            default:
                lock (_gate)
                {
                    _faults.Add(fault);
                }

                break;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync().ConfigureAwait(false);
        if (_runTask is not null)
        {
            try
            {
                await _runTask.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // Normal shutdown.
            }
        }

        await _link.DisposeAsync().ConfigureAwait(false);
        _stop.Dispose();
    }

    // ---- request handling ------------------------------------------------------------------

    private async Task ReceiveLoopAsync(CancellationToken cancellationToken)
    {
        await foreach (var incoming in _link.ReceiveAsync(cancellationToken).ConfigureAwait(false))
        {
            Trace(TraceDirection.Received, incoming.Frame);
            await HandleAsync(incoming, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task HandleAsync(IncomingMessage incoming, CancellationToken cancellationToken)
    {
        var frame = incoming.Frame;
        var reply = Process(frame);

        if (!frame.ReplyExpected)
        {
            return;
        }

        TimeSpan delay;
        bool drop;
        lock (_gate)
        {
            drop = _faults.OfType<DropNextReplyFault>().FirstOrDefault(f => f.MessageName == frame.Name) is { } dropFault
                && _faults.Remove(dropFault);
            delay = _faults.OfType<DelayRepliesFault>().Select(f => f.Delay).DefaultIfEmpty(TimeSpan.Zero).Max();
        }

        if (drop)
        {
            return;
        }

        if (delay > TimeSpan.Zero)
        {
            await Task.Delay(delay, _time, cancellationToken).ConfigureAwait(false);
        }

        Trace(TraceDirection.Sent, reply);
        _ = await incoming.ReplyAsync(reply, cancellationToken).ConfigureAwait(false);
    }

    private SecsFrame Process(SecsFrame frame)
    {
        try
        {
            if (frame.Is(1, 13))
            {
                return Establish();
            }

            if (frame.Is(1, 17))
            {
                return RequestOnLine();
            }

            if (frame.Is(1, 1))
            {
                return new SecsFrame(1, 2, false, SecsNode.List(SecsNode.Ascii(_definition.Name), SecsNode.Ascii(_definition.Version)));
            }

            if (frame.Is(2, 33))
            {
                return DefineReports(GemMessages.ParseDefineReport(frame));
            }

            if (frame.Is(2, 35))
            {
                return LinkReports(GemMessages.ParseLinkEventReport(frame));
            }

            if (frame.Is(2, 37))
            {
                return EnableEvents(GemMessages.ParseEnableEvents(frame));
            }
        }
        catch (SecsFormatException)
        {
            return frame.Is(2, 33) ? GemMessages.DefineReportResponse(DefineReportAck.InvalidFormat)
                : frame.Is(2, 35) ? GemMessages.LinkEventReportResponse(LinkReportAck.InvalidFormat)
                : Abort(frame);
        }

        return Abort(frame);
    }

    private static SecsFrame Abort(SecsFrame frame) => new(frame.Stream, 0, false);

    private SecsFrame Establish()
    {
        var rejected = Rejection(SetupStep.EstablishCommunications);
        return GemMessages.EstablishCommunicationsResponse(
            rejected is { } code ? (CommAck)code : CommAck.Accepted,
            _definition.Name,
            _definition.Version);
    }

    private SecsFrame RequestOnLine()
    {
        lock (_gate)
        {
            if (Rejection(SetupStep.RequestOnLine) is { } code)
            {
                return GemMessages.OnLineResponse((OnlineAck)code);
            }

            var ack = _onLine ? OnlineAck.AlreadyOnline : OnlineAck.Accepted;
            _onLine = true;
            return GemMessages.OnLineResponse(ack);
        }
    }

    private SecsFrame DefineReports(DefineReportRequest request)
    {
        lock (_gate)
        {
            var ack = Rejection(SetupStep.DefineReport) is { } code
                ? (DefineReportAck)code
                : _registry.Define(request.Reports);
            return GemMessages.DefineReportResponse(ack);
        }
    }

    private SecsFrame LinkReports(LinkEventReportRequest request)
    {
        lock (_gate)
        {
            var ack = Rejection(SetupStep.LinkReport) is { } code
                ? (LinkReportAck)code
                : _registry.Link(request.Links);
            return GemMessages.LinkEventReportResponse(ack);
        }
    }

    private SecsFrame EnableEvents(EnableEventsRequest request)
    {
        lock (_gate)
        {
            var ack = Rejection(SetupStep.EnableEvent) is { } code
                ? (EnableEventAck)code
                : _registry.SetEnabled(request.Enable, request.EventIds);

            if (ack == EnableEventAck.Accepted && request.Enable)
            {
                _configured = true;
            }

            return GemMessages.EnableEventsResponse(ack);
        }
    }

    // ---- helpers ---------------------------------------------------------------------------

    private byte? Rejection(SetupStep step)
    {
        lock (_gate)
        {
            return _faults.OfType<RejectSetupFault>().FirstOrDefault(f => f.Step == step)?.Code;
        }
    }

    /// <summary>Removes and returns the first fault of the given kind. The caller must hold the lock.</summary>
    private T? TakeFault<T>()
        where T : SimulatorFault
    {
        var fault = _faults.OfType<T>().FirstOrDefault();
        if (fault is not null)
        {
            _ = _faults.Remove(fault);
        }

        return fault;
    }

    private ReportData ToReportData(ReportDefinition report) =>
        new(report.ReportId, [.. report.VariableIds.Select(id => _values[id])]);

    private uint NextDataId() => unchecked((uint)Interlocked.Increment(ref _dataId));

    private void Trace(TraceDirection direction, SecsFrame frame)
    {
        if (MessageTraced is { } handler)
        {
            handler(this, new SecsTraceEventArgs(_time.GetUtcNow(), direction, frame));
        }
    }

    private static SecsNode DefaultValue(ValueFormat format) => format switch
    {
        ValueFormat.A => SecsNode.Ascii(string.Empty),
        ValueFormat.Boolean => SecsNode.Bool(false),
        ValueFormat.B => SecsNode.Binary(0),
        ValueFormat.F4 or ValueFormat.F8 => SecsNode.Float(format, 0),
        _ => SecsNode.Integer(format, Int128.Zero),
    };

    private static int FindFreePort(IPAddress address)
    {
        using var listener = new TcpListener(address, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
