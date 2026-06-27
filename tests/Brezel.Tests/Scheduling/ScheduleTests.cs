using Brezel.Scheduling;
using Xunit;

namespace Brezel.Tests.Scheduling;

public class ScheduleTests
{
    [Theory]
    [InlineData("30s",   30)]
    [InlineData("15m",   900)]
    [InlineData("2h",    7200)]
    [InlineData("1h30m", 5400)]
    [InlineData("90s",   90)]
    public void Duration_Parse(string s, int expectedSeconds)
    {
        Assert.Equal(TimeSpan.FromSeconds(expectedSeconds), Duration.Parse(s));
    }

    [Fact]
    public void Duration_Parse_UnknownUnit_Throws()
    {
        Assert.Throws<FormatException>(() => Duration.Parse("5x"));
    }

    [Theory]
    [InlineData("@hourly")]
    [InlineData("@daily")]
    [InlineData("@weekly")]
    [InlineData("@monthly")]
    [InlineData("@daily 09:30")]
    [InlineData("@every 15m")]
    [InlineData("* * * * *")]
    public void Schedule_Parse_ValidExprs(string expr)
    {
        // should not throw
        var s = Schedule.Parse(expr);
        Assert.NotNull(s);
    }

    [Fact]
    public void EverySchedule_GetNext_ReturnsNextAlignedTime()
    {
        var s = Schedule.Parse("@every 30m");
        // from :00 -> next is :30
        var from = new DateTime(2026, 3, 1, 10, 0, 0, DateTimeKind.Local);
        var next = s.GetNext(from);
        Assert.True(next > from);
        Assert.Equal(0, (int)next.ToUniversalTime().Subtract(DateTime.UnixEpoch).TotalSeconds % 1800);
    }

    [Fact]
    public void DailySchedule_GetNext()
    {
        var s = Schedule.Parse("@daily 09:30");
        var from = new DateTime(2026, 3, 1, 8, 0, 0);
        var next = s.GetNext(from);
        Assert.Equal(9, next.Hour);
        Assert.Equal(30, next.Minute);
        Assert.Equal(new DateOnly(2026, 3, 1), DateOnly.FromDateTime(next));
    }

    [Fact]
    public void RebootSchedule_FiresOnce()
    {
        var s = Schedule.Parse("@reboot");
        var now = DateTime.Now;
        var first = s.GetNext(now);
        Assert.Equal(now, first);
        var second = s.GetNext(now);
        Assert.Equal(DateTime.MaxValue, second);
    }

    [Fact]
    public void RebootSchedule_Parse_ReturnsRebootSchedule()
    {
        var s = Schedule.Parse("@reboot");
        Assert.IsType<RebootSchedule>(s);
    }
}
