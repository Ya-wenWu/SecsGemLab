namespace SecsGemLab.Core.Secs;

/// <summary>A SECS-II message: stream, function, the W-bit and an optional body.</summary>
internal sealed record SecsFrame(byte Stream, byte Function, bool ReplyExpected, SecsNode? Body = null)
{
    public string Name => $"S{Stream}F{Function}";

    public bool Is(int stream, int function) => Stream == stream && Function == function;
}
