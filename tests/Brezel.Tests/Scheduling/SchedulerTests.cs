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
        // 12:00 UTC = 13:00 in UTC+1
        var clock = new FixedClock(new DateTimeOffset(2026, 3, 25, 12, 0, 0, TimeSpan.Zero));
        var tz = TimeZoneInfo.CreateCustomTimeZone("test", TimeSpan.FromHours(1), "test", "test");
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

    [Fact]
    public void IsInvalidTime_DstGap_ReturnsTrue()
    {
        // Europe/Berlin: 2026-03-29 02:00 -> 03:00, so 02:30 is invalid
        var tzId = OperatingSystem.IsWindows() ? "W. Europe Standard Time" : "Europe/Berlin";
        TimeZoneInfo tz;
        try { tz = TimeZoneInfo.FindSystemTimeZoneById(tzId); }
        catch { return; } // skip if TZ not available on this platform
        var scheduler = new Scheduler(tz: tz);
        var gapTime = new DateTime(2026, 3, 29, 2, 30, 0);
        Assert.True(scheduler.IsInvalidTime(gapTime));
        var validTime = new DateTime(2026, 3, 29, 1, 30, 0);
        Assert.False(scheduler.IsInvalidTime(validTime));
    }

    [Fact(Skip = "TODO: clocks going back in october, see the run loop in Program.cs")]
    public void LocalNow_RepeatedHour_IsNotTheSameTime()
    {
        // 2026-10-25 in Berlin: 00:30 UTC is 02:30 CEST, 01:30 UTC is 02:30 CET
        var tz = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");
        var first  = new Scheduler(new FixedClock(new DateTimeOffset(2026, 10, 25, 0, 30, 0, TimeSpan.Zero)), tz);
        var second = new Scheduler(new FixedClock(new DateTimeOffset(2026, 10, 25, 1, 30, 0, TimeSpan.Zero)), tz);
        Assert.NotEqual(first.LocalNow(), second.LocalNow());
    }
}
