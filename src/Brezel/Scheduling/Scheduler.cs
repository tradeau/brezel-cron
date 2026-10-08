namespace Brezel.Scheduling;

/// <summary>Current time in the configured timezone.</summary>
public sealed class Scheduler
{
    private readonly IClock _clock;
    private readonly TimeZoneInfo _tz;

    /// <summary>Creates a scheduler. Defaults are the system clock and the system timezone.</summary>
    public Scheduler(IClock? clock = null, TimeZoneInfo? tz = null)
    {
        _clock = clock ?? SystemClock.Instance;
        _tz    = tz ?? TimeZoneInfo.Local;
    }

    /// <summary>Returns the current wall clock time in the configured timezone, without offset.</summary>
    public DateTime LocalNow()
    {
        var utc = _clock.UtcNow;
        // ConvertTime knows the DST rules
        return TimeZoneInfo.ConvertTime(utc, _tz).DateTime;
    }

    /// <summary>Returns true if this local time does not exist, because the clock jumps over it in spring.</summary>
    /// <remarks>
    /// Putain de DST. A job at 02:30 does not run on 2026-03-29 in Berlin: 02:30 does not exist on that
    /// day. It is skipped and runs again the day after.
    /// </remarks>
    public bool IsInvalidTime(DateTime dt)
        => _tz.IsInvalidTime(dt);

    /// <summary>
    /// Finds a timezone by id (<c>Europe/Berlin</c>). Prints a warning and uses the system timezone if the
    /// id is unknown.
    /// </summary>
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
