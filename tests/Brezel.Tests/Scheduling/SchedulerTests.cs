using Brezel.Scheduling;
using Xunit;

namespace Brezel.Tests.Scheduling;

public class SchedulerTests
{
    private sealed class FixedClock(DateTimeOffset now) : IClock
    {
        public DateTimeOffset UtcNow => now;
    }

    [Fact]
    public void LocalNow_ReturnsConvertedTime()
    {
        // 2026-03-25 12:00 UTC = 13:00 CET (UTC+1)
        var clock = new FixedClock(new DateTimeOffset(2026, 3, 25, 12, 0, 0, TimeSpan.Zero));
        var tz = TimeZoneInfo.FindSystemTimeZoneById("W. Europe Standard Time")
            ?? TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");
        var scheduler = new Scheduler(clock, tz);
        var local = scheduler.LocalNow();
        Assert.Equal(13, local.Hour);
        Assert.Equal(0, local.Minute);
    }

    [Fact]
    public void ResolveTimeZone_UnknownId_ReturnsLocal()
    {
        var tz = Scheduler.ResolveTimeZone("Zone/DoesNotExist_xyz");
        Assert.Equal(TimeZoneInfo.Local, tz);
    }

    [Fact]
    public void ResolveTimeZone_Null_ReturnsLocal()
    {
        var tz = Scheduler.ResolveTimeZone(null);
        Assert.Equal(TimeZoneInfo.Local, tz);
    }
}
