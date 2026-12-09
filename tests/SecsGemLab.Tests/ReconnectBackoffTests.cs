using SecsGemLab.Core.Gem;

namespace SecsGemLab.Tests;

public class ReconnectBackoffTests
{
    [Fact]
    public void Delays_DoubleUntilTheCap()
    {
        var backoff = new ReconnectBackoff(() => 0.5);

        var seconds = Enumerable.Range(0, 8).Select(_ => backoff.NextDelay().TotalSeconds).ToArray();

        Assert.Equal([1d, 2d, 4d, 8d, 16d, 30d, 30d, 30d], seconds);
    }

    [Fact]
    public void Jitter_StaysWithinTwentyPercent()
    {
        var low = new ReconnectBackoff(() => 0).NextDelay().TotalSeconds;
        var high = new ReconnectBackoff(() => 0.999).NextDelay().TotalSeconds;

        Assert.InRange(low, 0.79, 0.81);
        Assert.InRange(high, 1.19, 1.21);
    }

    [Fact]
    public void Reset_StartsOver()
    {
        var backoff = new ReconnectBackoff(() => 0.5);
        _ = backoff.NextDelay();
        _ = backoff.NextDelay();

        backoff.Reset();

        Assert.Equal(1d, backoff.NextDelay().TotalSeconds);
    }
}
