namespace Brezel.Scheduling;

public sealed class Scheduler
{
    private readonly IClock _clock;
    private readonly TimeZoneInfo _tz;

    public Scheduler(IClock? clock = null, TimeZoneInfo? tz = null)
    {
        _clock = clock ?? SystemClock.Instance;
        _tz    = tz ?? TimeZoneInfo.Local;
    }

    public DateTime LocalNow()
    {
        var utc = _clock.UtcNow;
        // ConvertTime knows the DST rules
        return TimeZoneInfo.ConvertTime(utc, _tz).DateTime;
    }

    public static TimeZoneInfo ResolveTimeZone(string? id)
    {
        if (string.IsNullOrEmpty(id)) return TimeZoneInfo.Local;
        try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
        catch (TimeZoneNotFoundException)
        {
            Console.Error.WriteLine($"timezone '{id}' not found, using local");
            return TimeZoneInfo.Local;
        }
    }
}
