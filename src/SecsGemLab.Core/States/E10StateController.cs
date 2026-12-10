using System.Diagnostics.CodeAnalysis;
using SecsGemLab.Core.Secs;

namespace SecsGemLab.Core.States;

internal enum StateChangeKind
{
    Changed,
    Unchanged,
    Rejected,
}

/// <summary>The outcome of applying one event. <see cref="Message"/> is set when something needs an operator's attention.</summary>
internal sealed record StateChangeResult(StateChangeKind Kind, E10State? Current, string? Message = null);

/// <summary>One stay in a state. <see cref="Since"/> is the time of the event that started it, not the time it was processed.</summary>
internal sealed record StateHistoryEntry(E10State State, DateTimeOffset Since, long RawValue);

/// <summary>A change that is passed on to a <see cref="IStateSink"/>.</summary>
internal sealed record StateChange(E10State? Previous, E10State Current, DateTimeOffset At, long RawValue);

/// <summary>Receives every state change. A later change can implement this to push the state to an MES.</summary>
internal interface IStateSink
{
    void OnStateChanged(StateChange change);
}

/// <summary>Keeps the changes it was given, mainly for tests and the UI.</summary>
internal sealed class InMemoryStateSink : IStateSink
{
    private readonly List<StateChange> _changes = [];
    private readonly object _gate = new();

    public IReadOnlyList<StateChange> Changes
    {
        get
        {
            lock (_gate)
            {
                return [.. _changes];
            }
        }
    }

    public void OnStateChanged(StateChange change)
    {
        lock (_gate)
        {
            _changes.Add(change);
        }
    }
}

/// <summary>
/// Turns the status variable of one collection event into an E10 state and remembers how long each
/// state lasted. It does not talk to an MES; sinks receive the changes.
/// </summary>
internal sealed class E10StateController
{
    public const int DefaultHistoryCapacity = 1000;

    private readonly E10Mapping _mapping;
    private readonly TimeProvider _time;
    private readonly int _capacity;
    private readonly IReadOnlyList<IStateSink> _sinks;
    private readonly Queue<StateHistoryEntry> _history = new();
    private readonly object _gate = new();
    private long _sinkFailures;

    public E10StateController(
        E10Mapping mapping,
        TimeProvider? timeProvider = null,
        int historyCapacity = DefaultHistoryCapacity,
        IEnumerable<IStateSink>? sinks = null)
    {
        ArgumentNullException.ThrowIfNull(mapping);
        ArgumentOutOfRangeException.ThrowIfLessThan(historyCapacity, 1);

        _mapping = mapping;
        _time = timeProvider ?? TimeProvider.System;
        _capacity = historyCapacity;
        _sinks = sinks is null ? [] : [.. sinks];
    }

    /// <summary>The current state, or null before the first accepted event.</summary>
    public E10State? Current
    {
        get
        {
            lock (_gate)
            {
                return _history.Count == 0 ? null : _history.Last().State;
            }
        }
    }

    /// <summary>The newest entries, oldest first. At most the history capacity.</summary>
    public IReadOnlyList<StateHistoryEntry> History
    {
        get
        {
            lock (_gate)
            {
                return [.. _history];
            }
        }
    }

    /// <summary>How many times a sink threw. The controller keeps working regardless.</summary>
    public long SinkFailures => Interlocked.Read(ref _sinkFailures);

    /// <summary>Applies one collection event, using the time the event was received as its timestamp.</summary>
    public StateChangeResult Apply(uint eventId, IReadOnlyDictionary<uint, SecsNode> variables, DateTimeOffset eventTime)
    {
        ArgumentNullException.ThrowIfNull(variables);

        if (eventId != _mapping.EventId)
        {
            return new StateChangeResult(StateChangeKind.Unchanged, Current);
        }

        if (!variables.TryGetValue(_mapping.VariableId, out var node) || node.IsList || node.FirstInteger is not { } big
            || node.Count != 1 || big < long.MinValue || big > long.MaxValue)
        {
            return new StateChangeResult(
                StateChangeKind.Rejected,
                Current,
                $"Event {eventId} does not carry a single integer in variable {_mapping.VariableId}.");
        }

        var raw = (long)big;
        if (_mapping.Map.TryGetValue(raw, out var state))
        {
            return Transition(state, raw, eventTime);
        }

        return _mapping.OnUnknown.Mode switch
        {
            UnknownValueMode.Fallback => Transition(_mapping.OnUnknown.Fallback!.Value, raw, eventTime),
            UnknownValueMode.Ignore => new StateChangeResult(StateChangeKind.Unchanged, Current),
            _ => new StateChangeResult(StateChangeKind.Rejected, Current, $"Status value {raw} has no E10 mapping."),
        };
    }

    /// <summary>Time spent in each state as of <paramref name="asOf"/>, counting only the retained history.</summary>
    public IReadOnlyDictionary<E10State, TimeSpan> Durations(DateTimeOffset? asOf = null)
    {
        var end = asOf ?? _time.GetUtcNow();
        var entries = History;
        var totals = new Dictionary<E10State, TimeSpan>();

        for (var i = 0; i < entries.Count; i++)
        {
            var until = i + 1 < entries.Count ? entries[i + 1].Since : end;
            var span = until - entries[i].Since;
            if (span < TimeSpan.Zero)
            {
                span = TimeSpan.Zero;
            }

            totals[entries[i].State] = totals.GetValueOrDefault(entries[i].State) + span;
        }

        return totals;
    }

    private StateChangeResult Transition(E10State state, long raw, DateTimeOffset at)
    {
        StateChange change;
        lock (_gate)
        {
            var previous = _history.Count == 0 ? (E10State?)null : _history.Last().State;
            if (previous == state)
            {
                return new StateChangeResult(StateChangeKind.Unchanged, state);
            }

            _history.Enqueue(new StateHistoryEntry(state, at, raw));
            while (_history.Count > _capacity)
            {
                _ = _history.Dequeue();
            }

            change = new StateChange(previous, state, at, raw);
        }

        foreach (var sink in _sinks)
        {
            Notify(sink, change);
        }

        return new StateChangeResult(StateChangeKind.Changed, state);
    }

    [SuppressMessage(
        "Design",
        "CA1031:Do not catch general exception types",
        Justification = "A faulty sink must not stop state tracking.")]
    private void Notify(IStateSink sink, StateChange change)
    {
        try
        {
            sink.OnStateChanged(change);
        }
        catch (Exception)
        {
            _ = Interlocked.Increment(ref _sinkFailures);
        }
    }
}
