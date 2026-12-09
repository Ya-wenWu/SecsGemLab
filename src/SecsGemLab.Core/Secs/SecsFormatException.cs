using System.Diagnostics.CodeAnalysis;

namespace SecsGemLab.Core.Secs;

/// <summary>Raised when a received message does not have the shape its stream and function require.</summary>
[SuppressMessage(
    "Design",
    "CA1064:Exceptions should be public",
    Justification = "The solution shares types through InternalsVisibleTo; the exception never crosses a public API.")]
internal sealed class SecsFormatException : Exception
{
    public SecsFormatException()
    {
    }

    public SecsFormatException(string message)
        : base(message)
    {
    }

    public SecsFormatException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
