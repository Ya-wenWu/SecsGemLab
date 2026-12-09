using System.Threading.Channels;
using SecsGemLab.Core.Secs;

namespace SecsGemLab.Hsms.Links;

/// <summary>
/// Two linked endpoints inside one process. Used by unit tests and by demos where opening a socket
/// adds nothing. Messages are immutable, so they are passed by reference.
/// </summary>
internal sealed class InMemoryLink : ISecsLink
{
    private readonly Channel<IncomingMessage> _inbox = Channel.CreateUnbounded<IncomingMessage>();
    private readonly SharedState _state;
    private InMemoryLink? _peer;

    private InMemoryLink(SharedState state) => _state = state;

    public bool IsSelected => _state.Selected;

    /// <summary>Creates a connected host side and equipment side.</summary>
    public static (InMemoryLink Host, InMemoryLink Equipment) CreatePair()
    {
        var state = new SharedState();
        var host = new InMemoryLink(state);
        var equipment = new InMemoryLink(state);
        host._peer = equipment;
        equipment._peer = host;
        return (host, equipment);
    }

    /// <summary>Simulates the TCP connection dropping: waiting senders fail and <see cref="IsSelected"/> becomes false.</summary>
    public void Disconnect() => _state.Disconnect();

    /// <summary>Simulates the connection coming back.</summary>
    public void Reconnect() => _state.Selected = true;

    public async Task<SecsFrame?> SendAsync(SecsFrame frame, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(frame);

        if (!IsSelected || _peer is null)
        {
            throw new LinkException("The link is not selected.");
        }

        if (!frame.ReplyExpected)
        {
            _ = _peer._inbox.Writer.TryWrite(new IncomingMessage(frame, (_, _) => Task.FromResult(false)));
            return null;
        }

        var pending = new TaskCompletionSource<SecsFrame?>(TaskCreationOptions.RunContinuationsAsynchronously);
        _state.Track(pending);
        try
        {
            _ = _peer._inbox.Writer.TryWrite(new IncomingMessage(frame, (reply, _) =>
            {
                return Task.FromResult(pending.TrySetResult(reply));
            }));

            return await pending.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _state.Untrack(pending);
        }
    }

    public async IAsyncEnumerable<IncomingMessage> ReceiveAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var message in _inbox.Reader.ReadAllAsync(cancellationToken).ConfigureAwait(false))
        {
            yield return message;
        }
    }

    public ValueTask DisposeAsync()
    {
        _ = _inbox.Writer.TryComplete();
        return ValueTask.CompletedTask;
    }

    private sealed class SharedState
    {
        private readonly object _gate = new();
        private readonly List<TaskCompletionSource<SecsFrame?>> _pending = [];

        public volatile bool Selected = true;

        public void Track(TaskCompletionSource<SecsFrame?> pending)
        {
            lock (_gate)
            {
                _pending.Add(pending);
            }
        }

        public void Untrack(TaskCompletionSource<SecsFrame?> pending)
        {
            lock (_gate)
            {
                _ = _pending.Remove(pending);
            }
        }

        public void Disconnect()
        {
            TaskCompletionSource<SecsFrame?>[] waiting;
            lock (_gate)
            {
                Selected = false;
                waiting = [.. _pending];
            }

            foreach (var pending in waiting)
            {
                _ = pending.TrySetException(new LinkException("The connection was closed."));
            }
        }
    }
}
