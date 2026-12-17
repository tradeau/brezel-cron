using Brezel.Running;

namespace Brezel.Cli;

/// <summary>Texts of the <c>brezel list</c> table.</summary>
public static class ListFormat
{
    /// <summary>Last status of a job, for example <c>✅ ok (41m12s)</c>. A dash if it never ran.</summary>
    public static string Status(RunRecord? last)
    {
        if (last == null) return "-";
        if (last.Success)
            return last.Attempt > 1 ? $"⚠️ retried {last.Attempt - 1}x, ok" : $"✅ ok ({Duration(last.DurationMs)})";
        var what = last.ExitCode == -1 ? "timeout" : $"exit {last.ExitCode}";
        return $"❌ {what} ({Duration(last.DurationMs)})";
    }

    /// <summary>Short duration: <c>0.2s</c>, <c>35s</c>, <c>41m12s</c>, <c>2h05m</c>.</summary>
    public static string Duration(long ms)
    {
        var t = TimeSpan.FromMilliseconds(ms);
        if (t.TotalSeconds < 10) return $"{Math.Floor(t.TotalSeconds * 10) / 10:0.0}s";
        if (t.TotalMinutes < 1) return $"{t.Seconds}s";
        if (t.TotalHours < 1) return $"{t.Minutes}m{t.Seconds:00}s";
        return $"{(int)t.TotalHours}h{t.Minutes:00}m";
    }

    /// <summary>Name of the timezone at this time (<c>CET</c>, <c>CEST</c>), or the offset if it has no short name.</summary>
    public static string Zone(TimeZoneInfo tz, DateTime local)
    {
        var name = tz.IsDaylightSavingTime(local) ? tz.DaylightName : tz.StandardName;
        if (name.Length is > 0 and <= 5 && name.All(char.IsAsciiLetterUpper)) return name;
        var off = tz.GetUtcOffset(local);
        return $"{(off < TimeSpan.Zero ? '-' : '+')}{off:hh\\:mm}";
    }
}
