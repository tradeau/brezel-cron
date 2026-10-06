namespace Brezel.Running;

/// <summary>Waiting time between two attempts of a failed job.</summary>
public static class Backoff
{
    /// <summary>Upper limit, before jitter.</summary>
    public static readonly TimeSpan Max = TimeSpan.FromMinutes(5);

    /// <summary>Exponential backoff: 5s, 10s, 20s ... plus up to 20% of jitter.</summary>
    /// <param name="retry">Number of the retry, starts at 1.</param>
    /// <param name="rng">Random source, only for the tests.</param>
    public static TimeSpan Delay(int retry, Random? rng = null)
    {
        var baseSec = Math.Min(5 * Math.Pow(2, retry - 1), Max.TotalSeconds);
        // two jobs that fail together (network down at 03:00) must not hammer the server again
        // in the same second
        var jitter  = (rng ?? Random.Shared).NextDouble() * 0.2 * baseSec;
        return TimeSpan.FromSeconds(baseSec + jitter);
    }
}
