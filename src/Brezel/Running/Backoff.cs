namespace Brezel.Running;

public static class Backoff
{
    public static readonly TimeSpan Max = TimeSpan.FromMinutes(5);

    // retry 1 -> 5s, 2 -> 10s, 3 -> 20s ... + up to 20% jitter, so two jobs that fail
    // together (network down at 03:00) don't hammer the server again in the same second
    public static TimeSpan Delay(int retry, Random? rng = null)
    {
        var baseSec = Math.Min(5 * Math.Pow(2, retry - 1), Max.TotalSeconds);
        var jitter  = (rng ?? Random.Shared).NextDouble() * 0.2 * baseSec;
        return TimeSpan.FromSeconds(baseSec + jitter);
    }
}
