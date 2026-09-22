using Brezel.Running;
using Xunit;

namespace Brezel.Tests.Running;

public class BackoffTests
{
    [Theory]
    [InlineData(1, 5)]
    [InlineData(2, 10)]
    [InlineData(3, 20)]
    [InlineData(4, 40)]
    public void Delay_IsBasePlusUpTo20Percent(int retry, double baseSec)
    {
        var rng = new Random(42);
        for (int i = 0; i < 100; i++)
        {
            var d = Backoff.Delay(retry, rng).TotalSeconds;
            Assert.InRange(d, baseSec, baseSec * 1.2);
        }
    }

    [Fact]
    public void Delay_IsCapped()
    {
        var d = Backoff.Delay(20, new Random(1));
        Assert.InRange(d, Backoff.Max, Backoff.Max * 1.2);
    }

    [Fact]
    public void Delay_IsNotAlwaysTheSame()
    {
        var rng = new Random(7);
        var values = Enumerable.Range(0, 20).Select(_ => Backoff.Delay(2, rng)).Distinct().Count();
        Assert.True(values > 1);
    }

    [Fact]
    public void Delay_SameSeed_SameValue()
    {
        Assert.Equal(Backoff.Delay(3, new Random(123)), Backoff.Delay(3, new Random(123)));
    }
}
