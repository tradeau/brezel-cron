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

    // putain de DST : 02:30 does not exist on 2026-03-29, the clock jumps from 02:00 to 03:00 and the
    // job never matched. true for such a time, the job is skipped (like cron) and runs the next day.
    public bool IsInvalidTime(DateTime dt)
        => _tz.IsInvalidTime(dt);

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
