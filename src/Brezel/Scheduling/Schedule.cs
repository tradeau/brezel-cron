namespace Brezel.Scheduling;

public abstract class Schedule
{
    public abstract DateTime GetNext(DateTime from);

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

public sealed class CronSchedule(CronExpression cron) : Schedule
{
    public override DateTime GetNext(DateTime from) => cron.GetNext(from);
}

// runs once at startup, never again
public sealed class RebootSchedule : Schedule
{
    private bool _fired;

    public override DateTime GetNext(DateTime from)
    {
        if (_fired) return DateTime.MaxValue;
        _fired = true;
        return from;
    }

    public bool HasFired => _fired;
}

public sealed class EverySchedule(TimeSpan interval) : Schedule
{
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
