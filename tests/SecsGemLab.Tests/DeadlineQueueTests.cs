using SecsGemLab.Core.Algorithms;

namespace SecsGemLab.Tests;

public class DeadlineQueueTests
{
    private static readonly DateTimeOffset Epoch =
        new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void DequeuesDueEntriesInDeadlineOrder()
    {
        var queue = new DeadlineQueue<int, string>();
        queue.Schedule(1, "later", Epoch.AddSeconds(30));
        queue.Schedule(2, "earlier", Epoch.AddSeconds(10));
        queue.Schedule(3, "middle", Epoch.AddSeconds(20));

        Assert.True(queue.TryDequeueDue(Epoch.AddSeconds(10), out var key, out var value, out _));
        Assert.Equal(2, key);
        Assert.Equal("earlier", value);

        Assert.False(queue.TryDequeueDue(Epoch.AddSeconds(19), out _, out _, out _));

        Assert.True(queue.TryDequeueDue(Epoch.AddSeconds(20), out key, out value, out _));
        Assert.Equal(3, key);
        Assert.Equal("middle", value);
    }

    [Fact]
    public void ReschedulingKeyReplacesItsActiveDeadline()
    {
        var queue = new DeadlineQueue<int, string>();
        queue.Schedule(1, "obsolete", Epoch.AddSeconds(5));
        queue.Schedule(1, "current", Epoch.AddSeconds(15));

        Assert.Equal(1, queue.Count);
        Assert.False(queue.TryDequeueDue(Epoch.AddSeconds(5), out _, out _, out _));

        Assert.True(queue.TryDequeueDue(Epoch.AddSeconds(15), out var key, out var value, out _));
        Assert.Equal(1, key);
        Assert.Equal("current", value);
        Assert.Equal(0, queue.Count);
    }

    [Fact]
    public void CancelPreventsEntryFromBeingDequeued()
    {
        var queue = new DeadlineQueue<int, string>();
        queue.Schedule(7, "cancel me", Epoch.AddSeconds(1));

        Assert.True(queue.Cancel(7));
        Assert.False(queue.Cancel(7));
        Assert.False(queue.TryDequeueDue(Epoch.AddMinutes(1), out _, out _, out _));
        Assert.Equal(0, queue.Count);
    }

    [Fact]
    public void PeekReturnsEarliestActiveEntryAndSkipsStaleEntries()
    {
        var queue = new DeadlineQueue<int, string>();
        queue.Schedule(1, "old", Epoch.AddSeconds(1));
        queue.Schedule(1, "new", Epoch.AddSeconds(3));
        queue.Schedule(2, "first", Epoch.AddSeconds(2));

        Assert.True(queue.TryPeek(out var key, out var value, out var deadline));
        Assert.Equal(2, key);
        Assert.Equal("first", value);
        Assert.Equal(Epoch.AddSeconds(2), deadline);
    }

    [Fact]
    public void EqualDeadlinesAreDequeuedInInsertionOrder()
    {
        var queue = new DeadlineQueue<int, string>();
        queue.Schedule(1, "first", Epoch.AddSeconds(5));
        queue.Schedule(2, "second", Epoch.AddSeconds(5));

        Assert.True(queue.TryDequeueDue(Epoch.AddSeconds(5), out var key, out _, out _));
        Assert.Equal(1, key);
        Assert.True(queue.TryDequeueDue(Epoch.AddSeconds(5), out key, out _, out _));
        Assert.Equal(2, key);
    }
}
