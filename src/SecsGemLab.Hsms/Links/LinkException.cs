using System.Diagnostics.CodeAnalysis;

namespace SecsGemLab.Hsms.Links;

/// <summary>The connection failed, was closed, or a reply did not arrive.</summary>
[SuppressMessage(
    "Design",
    "CA1064:Exceptions should be public",
    Justification = "The solution shares types through InternalsVisibleTo; the exception never crosses a public API.")]
internal sealed class LinkException : Exception
{
    public LinkException()
    {
    }

    public LinkException(string message)
        : base(message)
    {
    }

    public LinkException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
