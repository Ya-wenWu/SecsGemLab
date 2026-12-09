using System.Diagnostics.CodeAnalysis;

namespace SecsGemLab.Core.Gem;

/// <summary>
/// Waiting times between attempts: 1 s, 2 s, 4 s ... capped at 30 s, each spread by up to 20 % so that
/// many clients do not retry at the same moment.
/// </summary>
internal sealed class ReconnectBackoff
{
    private static readonly TimeSpan First = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan Cap = TimeSpan.FromSeconds(30);

    private readonly Func<double> _random;
    private int _attempt;

    /// <param name="random">Returns a value in [0, 1). Replaceable so tests are deterministic.</param>
    public ReconnectBackoff(Func<double> random)
    {
        ArgumentNullException.ThrowIfNull(random);
        _random = random;
    }

    [SuppressMessage("Security", "CA5394:Do not use insecure randomness", Justification = "The random value only spreads retry times; it protects nothing.")]
    public ReconnectBackoff()
        : this(Random.Shared.NextDouble)
    {
    }

    public int Attempts => _attempt;

    public TimeSpan NextDelay()
    {
        var seconds = Math.Min(First.TotalSeconds * Math.Pow(2, Math.Min(_attempt, 16)), Cap.TotalSeconds);
        _attempt++;

        var spread = 1 + ((_random() * 0.4) - 0.2);
        return TimeSpan.FromSeconds(Math.Min(seconds * spread, Cap.TotalSeconds));
    }

    public void Reset() => _attempt = 0;
}
