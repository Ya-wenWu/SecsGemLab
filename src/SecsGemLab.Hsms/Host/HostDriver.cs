using System.Diagnostics.CodeAnalysis;
using SecsGemLab.Core.Definitions;
using SecsGemLab.Core.Gem;
using SecsGemLab.Core.Secs;
using SecsGemLab.Hsms.Links;

namespace SecsGemLab.Hsms.Host;

/// <summary>
/// The host side of a GEM equipment connection. Once the HSMS session is selected it establishes
/// communications (S1F13), requests ON-LINE (S1F17), defines, links and enables the reports described
/// by the driver definition (S2F33, S2F35, S2F37) and then decodes the S6F11 events that arrive.
/// If anything goes wrong or the connection drops, it starts over after a growing pause.
/// </summary>
/// <remarks>
/// The driver does not own the link: whoever created it disposes it. Event handlers run on the driver's
/// own tasks and must return quickly.
/// </remarks>
internal sealed class HostDriver : IAsyncDisposable
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(50);

    private readonly ISecsLink _link;
    private readonly DriverDefinition _definition;
    private readonly TimeProvider _time;
    private readonly ReconnectBackoff _backoff;
    private readonly TimeSpan _replyTimeout;
    private readonly Dictionary<uint, EventDefinition> _events;
    private readonly Dictionary<uint, VariableDefinition> _variables;
    private readonly CancellationTokenSource _stop = new();

    private Task? _runTask;
    private long _dataId;
    private long _subscriberFailures;
    private volatile DriverState _state = DriverState.Stopped;

    public HostDriver(
        ISecsLink link,
        DriverDefinition definition,
        TimeProvider? timeProvider = null,
        ReconnectBackoff? backoff = null,
        TimeSpan? replyTimeout = null)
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
        _backoff = backoff ?? new ReconnectBackoff();
        _replyTimeout = replyTimeout ?? TimeSpan.FromSeconds(definition.Communication.Timeouts.T3ReplySeconds);
        _events = definition.Events.ToDictionary(e => e.Id);
        _variables = definition.Variables.ToDictionary(v => v.Id);
    }

    public event EventHandler<DriverStateChangedEventArgs>? StateChanged;

    public event EventHandler<SetupFailedEventArgs>? SetupFailed;

    public event EventHandler<EquipmentEventArgs>? EventReceived;

    public event EventHandler<SecsTraceEventArgs>? MessageTraced;

    public event EventHandler<DriverWarningEventArgs>? Warning;

    public DriverState State => _state;

    /// <summary>How many times an event handler threw. The driver keeps running regardless.</summary>
    public long SubscriberFailures => Interlocked.Read(ref _subscriberFailures);

    /// <summary>Starts the connection loop in the background and returns at once.</summary>
    public Task StartAsync()
    {
        if (_runTask is not null)
        {
            throw new InvalidOperationException("The driver is already started.");
        }

        _runTask = Task.Run(() => RunAsync(_stop.Token));
        return Task.CompletedTask;
    }

    public async Task StopAsync()
    {
        await _stop.CancelAsync().ConfigureAwait(false);
        if (_runTask is not null)
        {
            await _runTask.ConfigureAwait(false);
        }
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync().ConfigureAwait(false);
        _stop.Dispose();
    }

    /// <summary>The connection loop. Returns when <paramref name="cancellationToken"/> is cancelled.</summary>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                SetState(DriverState.Connecting);

                try
                {
                    await WaitUntilSelectedAsync(cancellationToken).ConfigureAwait(false);
                    await RunSessionAsync(cancellationToken).ConfigureAwait(false);
                }
                catch (SetupException ex)
                {
                    Raise(SetupFailed, new SetupFailedEventArgs(ex.Step, ex.Code, ex.Message));
                }
                catch (Exception ex) when (ex is LinkException or TimeoutException or SecsFormatException)
                {
                    Raise(Warning, new DriverWarningEventArgs($"The session ended: {ex.Message}"));
                }

                SetState(DriverState.Connecting);
                await Task.Delay(_backoff.NextDelay(), _time, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Normal shutdown.
        }
        finally
        {
            SetState(DriverState.Stopped);
        }
    }

    private async Task WaitUntilSelectedAsync(CancellationToken cancellationToken)
    {
        while (!_link.IsSelected)
        {
            await Task.Delay(PollInterval, _time, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task RunSessionAsync(CancellationToken cancellationToken)
    {
        using var session = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var receive = ReceiveLoopAsync(session.Token);
        var watch = WatchLinkAsync(session.Token);

        try
        {
            await SetupAsync(session.Token).ConfigureAwait(false);
            SetState(DriverState.Running);
            _backoff.Reset();

            var finished = await Task.WhenAny(receive, watch).ConfigureAwait(false);
            await finished.ConfigureAwait(false);
        }
        finally
        {
            await session.CancelAsync().ConfigureAwait(false);
            await IgnoreCancellationAsync(receive).ConfigureAwait(false);
            await IgnoreCancellationAsync(watch).ConfigureAwait(false);
        }
    }

    private async Task WatchLinkAsync(CancellationToken cancellationToken)
    {
        while (_link.IsSelected)
        {
            await Task.Delay(PollInterval, _time, cancellationToken).ConfigureAwait(false);
        }

        throw new LinkException("The connection was lost.");
    }

    private static async Task IgnoreCancellationAsync(Task task)
    {
        try
        {
            await task.ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is OperationCanceledException or LinkException)
        {
            // The session is over; the outcome was already handled.
        }
    }

    // ---- setup -----------------------------------------------------------------------------

    private async Task SetupAsync(CancellationToken cancellationToken)
    {
        SetState(DriverState.EstablishingCommunications);
        var established = await ExchangeAsync(
            GemMessages.EstablishCommunicationsRequest(),
            SetupStep.EstablishCommunications,
            frame => GemMessages.ParseEstablishCommunicationsResponse(frame).Code,
            cancellationToken).ConfigureAwait(false);
        Require(SetupStep.EstablishCommunications, established, 0);

        SetState(DriverState.RequestingOnLine);
        var onLine = await ExchangeAsync(
            GemMessages.OnLineRequest(),
            SetupStep.RequestOnLine,
            GemMessages.ParseOnLineResponse,
            cancellationToken).ConfigureAwait(false);
        Require(SetupStep.RequestOnLine, onLine, (byte)OnlineAck.Accepted, (byte)OnlineAck.AlreadyOnline);

        SetState(DriverState.ConfiguringReports);
        await ConfigureReportsAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task ConfigureReportsAsync(CancellationToken cancellationToken)
    {
        var reports = _definition.Events.SelectMany(e => e.Reports).ToList();

        var deleted = await ExchangeAsync(
            GemMessages.DefineReport(NextDataId(), []),
            SetupStep.DefineReport,
            GemMessages.ParseDefineReportResponse,
            cancellationToken).ConfigureAwait(false);
        Require(SetupStep.DefineReport, deleted, 0);

        if (reports.Count > 0)
        {
            var defined = await ExchangeAsync(
                GemMessages.DefineReport(NextDataId(), [.. reports.Select(r => new ReportDefinition(r.Id, r.VariableIds))]),
                SetupStep.DefineReport,
                GemMessages.ParseDefineReportResponse,
                cancellationToken).ConfigureAwait(false);
            Require(SetupStep.DefineReport, defined, 0);
        }

        var links = _definition.Events
            .Where(e => e.Reports.Count > 0)
            .Select(e => new EventLink(e.Id, [.. e.Reports.Select(r => r.Id)]))
            .ToList();
        if (links.Count > 0)
        {
            var linked = await ExchangeAsync(
                GemMessages.LinkEventReport(NextDataId(), links),
                SetupStep.LinkReport,
                GemMessages.ParseLinkEventReportResponse,
                cancellationToken).ConfigureAwait(false);
            Require(SetupStep.LinkReport, linked, 0);
        }

        foreach (var enable in new[] { true, false })
        {
            var ids = _definition.Events.Where(e => e.Enabled == enable).Select(e => e.Id).ToList();
            if (ids.Count == 0)
            {
                continue;
            }

            var result = await ExchangeAsync(
                GemMessages.EnableEvents(enable, ids),
                SetupStep.EnableEvent,
                GemMessages.ParseEnableEventsResponse,
                cancellationToken).ConfigureAwait(false);
            Require(SetupStep.EnableEvent, result, 0);
        }
    }

    private async Task<byte> ExchangeAsync(
        SecsFrame request,
        SetupStep step,
        Func<SecsFrame, byte> parse,
        CancellationToken cancellationToken)
    {
        var reply = await RequestAsync(request, cancellationToken).ConfigureAwait(false)
            ?? throw new SetupException(step, -1, $"No reply to {request.Name}.");

        try
        {
            return parse(reply);
        }
        catch (SecsFormatException ex)
        {
            throw new SetupException(step, -1, ex.Message);
        }
    }

    private static void Require(SetupStep step, byte actual, params byte[] accepted)
    {
        if (!accepted.Contains(actual))
        {
            throw new SetupException(step, actual, $"The equipment answered with code {actual} during {step}.");
        }
    }

    // ---- receiving -------------------------------------------------------------------------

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

        if (frame.Is(6, 11))
        {
            await HandleEventReportAsync(incoming, cancellationToken).ConfigureAwait(false);
        }
        else if (frame.Is(1, 13))
        {
            await ReplyAsync(incoming, GemMessages.EstablishCommunicationsResponseFromHost(CommAck.Accepted), cancellationToken).ConfigureAwait(false);
        }
        else if (frame.Is(1, 1))
        {
            await ReplyAsync(incoming, new SecsFrame(1, 2, false, SecsNode.List()), cancellationToken).ConfigureAwait(false);
        }
        else if (frame.ReplyExpected)
        {
            Raise(Warning, new DriverWarningEventArgs($"{frame.Name} is not supported; answered with S{frame.Stream}F0."));
            await ReplyAsync(incoming, new SecsFrame(frame.Stream, 0, false), cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task HandleEventReportAsync(IncomingMessage incoming, CancellationToken cancellationToken)
    {
        byte ack = 0;
        try
        {
            var decoded = Decode(GemMessages.ParseEventReport(incoming.Frame));
            Raise(EventReceived, decoded);
        }
        catch (SecsFormatException ex)
        {
            ack = 1;
            Raise(Warning, new DriverWarningEventArgs($"An event report was rejected: {ex.Message}"));
        }

        await ReplyAsync(incoming, GemMessages.EventReportResponse(ack), cancellationToken).ConfigureAwait(false);
    }

    private EquipmentEventArgs Decode(EventReportMessage report)
    {
        if (!_events.TryGetValue(report.EventId, out var evt))
        {
            throw new SecsFormatException($"Event {report.EventId} is not in the driver definition.");
        }

        var values = new Dictionary<uint, SecsNode>();
        foreach (var data in report.Reports)
        {
            var spec = evt.Reports.FirstOrDefault(r => r.Id == data.ReportId)
                ?? throw new SecsFormatException($"Report {data.ReportId} is not linked to event {evt.Id}.");

            if (data.Values.Count != spec.VariableIds.Count)
            {
                throw new SecsFormatException($"Report {spec.Id} carries {data.Values.Count} values but defines {spec.VariableIds.Count}.");
            }

            for (var i = 0; i < spec.VariableIds.Count; i++)
            {
                var variable = _variables[spec.VariableIds[i]];
                var value = data.Values[i];

                if (value.IsList || value.Format != variable.Format)
                {
                    throw new SecsFormatException($"Variable {variable.Id} ({variable.Name}) must be {variable.Format}.");
                }

                values[variable.Id] = value;
            }
        }

        return new EquipmentEventArgs(evt.Id, evt.Name, report.DataId, _time.GetUtcNow(), values);
    }

    private async Task ReplyAsync(IncomingMessage incoming, SecsFrame reply, CancellationToken cancellationToken)
    {
        if (!incoming.Frame.ReplyExpected)
        {
            return;
        }

        Trace(TraceDirection.Sent, reply);
        _ = await incoming.ReplyAsync(reply, cancellationToken).ConfigureAwait(false);
    }

    // ---- plumbing --------------------------------------------------------------------------

    private async Task<SecsFrame?> RequestAsync(SecsFrame request, CancellationToken cancellationToken)
    {
        Trace(TraceDirection.Sent, request);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_replyTimeout);

        SecsFrame? reply;
        try
        {
            reply = await _link.SendAsync(request, timeout.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException($"Timed out waiting for the reply to {request.Name}.", ex);
        }

        if (reply is not null)
        {
            Trace(TraceDirection.Received, reply);
        }

        return reply;
    }

    private uint NextDataId() => unchecked((uint)Interlocked.Increment(ref _dataId));

    private void Trace(TraceDirection direction, SecsFrame frame)
    {
        if (MessageTraced is { } handler)
        {
            handler(this, new SecsTraceEventArgs(_time.GetUtcNow(), direction, frame));
        }
    }

    private void SetState(DriverState state)
    {
        var previous = _state;
        if (previous == state)
        {
            return;
        }

        _state = state;
        Raise(StateChanged, new DriverStateChangedEventArgs(previous, state));
    }

    [SuppressMessage(
        "Design",
        "CA1031:Do not catch general exception types",
        Justification = "A faulty subscriber must not stop the connection loop.")]
    private void Raise<TArgs>(EventHandler<TArgs>? handler, TArgs args)
    {
        try
        {
            handler?.Invoke(this, args);
        }
        catch (Exception)
        {
            // Subscribers are not trusted to behave; the count lets tests and diagnostics notice it.
            _ = Interlocked.Increment(ref _subscriberFailures);
        }
    }
}
