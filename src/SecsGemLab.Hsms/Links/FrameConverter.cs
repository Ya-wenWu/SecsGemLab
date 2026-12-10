using Secs4Net;
using SecsGemLab.Core.Secs;

namespace SecsGemLab.Hsms.Links;

internal static class FrameConverter
{
    public static SecsMessage ToMessage(SecsFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);

        return new SecsMessage(frame.Stream, frame.Function, frame.ReplyExpected)
        {
            Name = frame.Name,
            SecsItem = frame.Body is null ? null : ItemConverter.ToItem(frame.Body),
        };
    }

    public static SecsFrame ToFrame(SecsMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);

        return new SecsFrame(
            message.S,
            message.F,
            message.ReplyExpected,
            message.SecsItem is null ? null : ItemConverter.FromItem(message.SecsItem));
    }
}
