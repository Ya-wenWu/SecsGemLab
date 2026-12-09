using System.Runtime.CompilerServices;
using Microsoft.Extensions.Options;
using Secs4Net;
using SecsGemLab.Core.Secs;

namespace SecsGemLab.Hsms.Links;

/// <summary>An HSMS connection over TCP, backed by Secs4Net.</summary>
internal sealed class Secs4NetLink : ISecsLink
{
    private readonly HsmsConnection _connection;
    private readonly SecsGem _secsGem;
    private readonly CancellationTokenSource _lifetime = new();

    private Secs4NetLink(HsmsConnection connection, SecsGem secsGem)
    {
        _connection = connection;
        _secsGem = secsGem;
    }

    public bool IsSelected => _connection.State is ConnectionState.Selected;

    /// <summary>Opens the connection (listening or connecting, depending on the settings) and returns at once.</summary>
    public static Secs4NetLink Start(LinkSettings settings, ISecsGemLogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var options = Options.Create(new SecsGemOptions
        {
            IsActive = settings.IsActive,
            DeviceId = settings.DeviceId,
            IpAddress = settings.Address,
            Port = settings.Port,
            T3 = ToMilliseconds(settings.Timeouts.T3Reply),
            T5 = ToMilliseconds(settings.Timeouts.T5ConnectSeparation),
            T6 = ToMilliseconds(settings.Timeouts.T6ControlTransaction),
            T7 = ToMilliseconds(settings.Timeouts.T7NotSelected),
            T8 = ToMilliseconds(settings.Timeouts.T8NetworkIntercharacter),
            LinkTestInterval = settings.LinkTestIntervalSeconds * 1000,
        });

        var secsLogger = logger ?? new QuietLogger();
        var connection = new HsmsConnection(options, secsLogger);
        var link = new Secs4NetLink(connection, new SecsGem(options, connection, secsLogger));
        connection.Start(link._lifetime.Token);
        return link;
    }

    public async Task<SecsFrame?> SendAsync(SecsFrame frame, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(frame);

        try
        {
            using var message = FrameConverter.ToMessage(frame);
            using var reply = await _secsGem.SendAsync(message, cancellationToken).ConfigureAwait(false);
            return reply is null ? null : FrameConverter.ToFrame(reply);
        }
        catch (SecsException ex)
        {
            throw new LinkException(ex.Message, ex);
        }
    }

    public async IAsyncEnumerable<IncomingMessage> ReceiveAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var primary in _secsGem.GetPrimaryMessageAsync(cancellationToken).ConfigureAwait(false))
        {
            var frame = FrameConverter.ToFrame(primary.PrimaryMessage);
            yield return new IncomingMessage(frame, async (reply, token) =>
            {
                using var message = FrameConverter.ToMessage(reply);
                return await primary.TryReplyAsync(message, token).ConfigureAwait(false);
            });
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _lifetime.CancelAsync().ConfigureAwait(false);
        _secsGem.Dispose();
        await _connection.DisposeAsync().ConfigureAwait(false);
        _lifetime.Dispose();
    }

    private static int ToMilliseconds(TimeSpan value) => checked((int)value.TotalMilliseconds);

    /// <summary>Secs4Net requires a logger; message tracing is done by the driver instead.</summary>
    private sealed class QuietLogger : ISecsGemLogger
    {
        public void MessageIn(SecsMessage msg, int id)
        {
            // Intentionally silent: the driver traces messages itself.
        }

        public void MessageOut(SecsMessage msg, int id)
        {
            // Intentionally silent: the driver traces messages itself.
        }

        public void Debug(string msg)
        {
            // Intentionally silent: the driver traces messages itself.
        }

        public void Info(string msg)
        {
            // Intentionally silent: the driver traces messages itself.
        }

        public void Warning(string msg)
        {
            // Intentionally silent: the driver traces messages itself.
        }

        public void Error(string msg)
        {
            // Intentionally silent: the driver traces messages itself.
        }

        public void Error(string msg, Exception ex)
        {
            // Intentionally silent: the driver traces messages itself.
        }

        public void Error(string msg, SecsMessage? message, Exception? ex)
        {
            // Intentionally silent: the driver traces messages itself.
        }
    }
}
