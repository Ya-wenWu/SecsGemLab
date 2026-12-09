using System.Globalization;

namespace SecsGemLab.Core.States;

internal enum UnknownValueMode
{
    /// <summary>Keep the current state and report a warning.</summary>
    Reject,

    /// <summary>Keep the current state without a warning.</summary>
    Ignore,

    /// <summary>Switch to the fallback state.</summary>
    Fallback,
}

/// <summary>What to do with a status value that has no entry in the mapping.</summary>
internal sealed record UnknownValuePolicy(UnknownValueMode Mode, E10State? Fallback = null)
{
    public static UnknownValuePolicy Reject { get; } = new(UnknownValueMode.Reject);

    /// <summary>Parses <c>Reject</c>, <c>Ignore</c> or <c>Fallback:&lt;state&gt;</c>.</summary>
    public static bool TryParse(string? text, out UnknownValuePolicy policy)
    {
        policy = Reject;
        if (string.IsNullOrEmpty(text))
        {
            return true;
        }

        const string FallbackPrefix = "Fallback:";
        if (text == nameof(UnknownValueMode.Reject))
        {
            return true;
        }

        if (text == nameof(UnknownValueMode.Ignore))
        {
            policy = new UnknownValuePolicy(UnknownValueMode.Ignore);
            return true;
        }

        if (text.StartsWith(FallbackPrefix, StringComparison.Ordinal)
            && Enum.TryParse<E10State>(text[FallbackPrefix.Length..], ignoreCase: false, out var state)
            && Enum.IsDefined(state))
        {
            policy = new UnknownValuePolicy(UnknownValueMode.Fallback, state);
            return true;
        }

        return false;
    }

    public override string ToString() => Mode == UnknownValueMode.Fallback
        ? string.Create(CultureInfo.InvariantCulture, $"Fallback:{Fallback}")
        : Mode.ToString();
}

/// <summary>Which event carries the status, which variable holds it and how its values map to E10 states.</summary>
internal sealed record E10Mapping(
    uint EventId,
    uint VariableId,
    IReadOnlyDictionary<long, E10State> Map,
    UnknownValuePolicy OnUnknown);
