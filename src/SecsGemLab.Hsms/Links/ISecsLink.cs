using SecsGemLab.Core.Secs;

namespace SecsGemLab.Hsms.Links;

/// <summary>
/// One end of an HSMS connection, expressed in our own message types so that everything above it can be
/// tested without a network and without the Secs4Net types.
/// </summary>
internal interface ISecsLink : IAsyncDisposable
{
    /// <summary>True while the HSMS session is selected and messages can be exchanged.</summary>
    bool IsSelected { get; }

    /// <summary>
    /// Sends a message. When the W-bit is set it waits for the reply and returns it; otherwise it returns null.
    /// </summary>
    /// <exception cref="LinkException">The connection failed or the reply did not arrive in time.</exception>
    Task<SecsFrame?> SendAsync(SecsFrame frame, CancellationToken cancellationToken);

    /// <summary>The primary messages sent by the other side, in arrival order.</summary>
    IAsyncEnumerable<IncomingMessage> ReceiveAsync(CancellationToken cancellationToken);
}

/// <summary>A primary message received from the other side, with the means to answer it.</summary>
internal sealed class IncomingMessage
{
    private readonly Func<SecsFrame, CancellationToken, Task<bool>> _reply;

    public IncomingMessage(SecsFrame frame, Func<SecsFrame, CancellationToken, Task<bool>> reply)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(reply);

        Frame = frame;
        _reply = reply;
    }

    public SecsFrame Frame { get; }

    /// <summary>Sends the secondary message. Returns false when the other side no longer waits for it.</summary>
    public Task<bool> ReplyAsync(SecsFrame reply, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(reply);
        return _reply(reply, cancellationToken);
    }
}
