using System.Text;

namespace SecsGemLab.Core.Secs;

/// <summary>Renders messages as SML, the text form engineers read in equipment logs.</summary>
internal static class Sml
{
    public static string Format(SecsFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);

        var builder = new StringBuilder();
        builder.Append(frame.Name);
        if (frame.ReplyExpected)
        {
            builder.Append(" W");
        }

        if (frame.Body is not null)
        {
            builder.Append('\n');
            Append(builder, frame.Body, 0);
        }

        builder.Append('.');
        return builder.ToString();
    }

    internal static void Append(StringBuilder builder, SecsNode node, int depth)
    {
        var indent = new string(' ', depth * 2);
        builder.Append(indent);

        if (node.IsList)
        {
            builder.Append("<L [").Append(node.Children.Count).Append(']');
            foreach (var child in node.Children)
            {
                builder.Append('\n');
                Append(builder, child, depth + 1);
            }

            builder.Append('\n').Append(indent).Append('>');
            return;
        }

        builder.Append('<').Append(node.Format.ToString()).Append(' ').Append(node.ToDisplayString()).Append('>');
    }
}
