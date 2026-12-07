namespace SecsGemLab.Core.Algorithms;

/// <summary>
/// Schedules keyed values by deadline. Re-scheduling a key replaces its active entry;
/// cancellation and replacement use lazy deletion so removal from the heap stays O(1).
/// </summary>
/// <remarks>
/// The queue is not thread-safe. Callers that share it across threads must synchronize access.
/// Time is supplied by the caller to keep the type deterministic and straightforward to test.
/// </remarks>
internal sealed class DeadlineQueue<TKey, TValue> where TKey : notnull
{
    private sealed record Entry(TKey Key, TValue Value, DateTimeOffset Deadline, long Sequence);

    private readonly Dictionary<TKey, Entry> _active = new();
    private readonly PriorityQueue<Entry, (long DeadlineTicks, long Sequence)> _queue = new();
    private long _nextSequence;

    /// <summary>Number of currently active keys, excluding stale heap entries.</summary>
    public int Count => _active.Count;

    /// <summary>
    /// Adds a deadline or replaces the existing deadline for the same key.
    /// Expected time: O(log n), where n is the number of heap entries.
    /// </summary>
    public void Schedule(TKey key, TValue value, DateTimeOffset deadline)
    {
        ArgumentNullException.ThrowIfNull(key);

        var entry = new Entry(key, value, deadline, checked(++_nextSequence));
        _active[key] = entry;
        _queue.Enqueue(entry, (deadline.UtcDateTime.Ticks, entry.Sequence));
    }

    /// <summary>
    /// Cancels the active deadline for a key. Returns false when the key is not scheduled.
    /// Time: O(1) expected; its stale heap node is discarded lazily.
    /// </summary>
    public bool Cancel(TKey key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return _active.Remove(key);
    }

    /// <summary>
    /// Returns the earliest active deadline without removing it.
    /// Stale heap nodes are discarded before inspecting the head.
    /// </summary>
    public bool TryPeek(out TKey key, out TValue value, out DateTimeOffset deadline)
    {
        DiscardStaleEntries();

        if (_queue.TryPeek(out var entry, out _))
        {
            key = entry.Key;
            value = entry.Value;
            deadline = entry.Deadline;
            return true;
        }

        key = default!;
        value = default!;
        deadline = default;
        return false;
    }

    /// <summary>
    /// Removes and returns the earliest active entry only when its deadline is due.
    /// Time: O(log n) for a successful dequeue, amortized across stale-node cleanup.
    /// </summary>
    public bool TryDequeueDue(
        DateTimeOffset now,
        out TKey key,
        out TValue value,
        out DateTimeOffset deadline)
    {
        DiscardStaleEntries();

        if (!_queue.TryPeek(out var entry, out _) || entry.Deadline > now)
        {
            key = default!;
            value = default!;
            deadline = default;
            return false;
        }

        _queue.Dequeue();
        _active.Remove(entry.Key);

        key = entry.Key;
        value = entry.Value;
        deadline = entry.Deadline;
        return true;
    }

    private void DiscardStaleEntries()
    {
        while (_queue.TryPeek(out var entry, out _) &&
               (!_active.TryGetValue(entry.Key, out var active) ||
                !ReferenceEquals(entry, active)))
        {
            _queue.Dequeue();
        }
    }
}
