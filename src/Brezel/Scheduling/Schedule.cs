namespace Brezel.Scheduling;

/// <summary>
/// When a job runs. Created from the <c>schedule</c> string of a job with <see cref="Parse"/>.
/// </summary>
public abstract class Schedule
{
    /// <summary>Returns the next run strictly after <paramref name="from"/>, in the same local time.</summary>
    public abstract DateTime GetNext(DateTime from);

    /// <summary>
    /// Parses a cron expression or one of the shortcuts: <c>@every 15m</c>, <c>@daily 03:30</c>,
    /// <c>@hourly</c>, <c>@daily</c>, <c>@weekly</c>, <c>@monthly</c>, <c>@reboot</c>.
    /// </summary>
    /// <exception cref="FormatException">The string is not a valid schedule.</exception>
    public static Schedule Parse(string expr)
    {
        expr = expr.Trim();

        if (expr.StartsWith("@every ", StringComparison.Ordinal))
            return new EverySchedule(Duration.Parse(expr[7..]));

        if (expr.StartsWith("@daily ", StringComparison.Ordinal))
        {
            var hm = expr[7..].Split(':');
            if (hm.Length != 2 || !int.TryParse(hm[0], out var h) || !int.TryParse(hm[1], out var m))
                throw new FormatException($"bad @daily time: '{expr}'");
            return new CronSchedule(CronExpression.Parse($"{m} {h} * * *"));
        }

        return expr switch
        {
            "@hourly"  => new CronSchedule(CronExpression.Parse("0 * * * *")),
            "@daily"   => new CronSchedule(CronExpression.Parse("0 0 * * *")),
            "@weekly"  => new CronSchedule(CronExpression.Parse("0 0 * * 0")),
            "@monthly" => new CronSchedule(CronExpression.Parse("0 0 1 * *")),
            "@reboot"  => new RebootSchedule(),
            _          => new CronSchedule(CronExpression.Parse(expr)),
        };
    }
}

/// <summary>A schedule backed by a <see cref="CronExpression"/>.</summary>
public sealed class CronSchedule(CronExpression cron) : Schedule
{
    /// <inheritdoc/>
    public override DateTime GetNext(DateTime from) => cron.GetNext(from);
}

/// <summary>Runs once when the daemon starts (<c>@reboot</c>), never again.</summary>
public sealed class RebootSchedule : Schedule
{
    private bool _fired;

    /// <inheritdoc/>
    public override DateTime GetNext(DateTime from)
    {
        if (_fired) return DateTime.MaxValue;
        _fired = true;
        return from;
    }

    /// <summary>True once <see cref="GetNext"/> has returned the startup run.</summary>
    public bool HasFired => _fired;
}

/// <summary>Runs at a fixed interval (<c>@every 15m</c>).</summary>
/// <remarks>
/// Aligned on the unix epoch and not on the start of the daemon, so a restart doesn't shift the runs.
/// The run loop works per minute: an interval under <c>1m</c> doesn't run more often.
/// </remarks>
public sealed class EverySchedule(TimeSpan interval) : Schedule
{
    /// <inheritdoc/>
    public override DateTime GetNext(DateTime from)
    {
        // align to interval boundaries from epoch
        var fromSecs = (long)from.ToUniversalTime().Subtract(DateTime.UnixEpoch).TotalSeconds;
        var intervalSecs = (long)interval.TotalSeconds;
        if (intervalSecs <= 0) throw new InvalidOperationException("interval must be > 0");
        var nextSecs = ((fromSecs / intervalSecs) + 1) * intervalSecs;
        return DateTime.UnixEpoch.AddSeconds(nextSecs).ToLocalTime();
    }
}
