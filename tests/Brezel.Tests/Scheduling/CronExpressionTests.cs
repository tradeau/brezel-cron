using Brezel.Scheduling;
using Xunit;

namespace Brezel.Tests.Scheduling;

public class CronExpressionTests
{
    [Theory]
    [InlineData("* * * * *",  2026, 3, 1, 14, 30, true)]
    [InlineData("30 * * * *", 2026, 3, 1, 14, 30, true)]
    [InlineData("30 * * * *", 2026, 3, 1, 14, 31, false)]
    [InlineData("0 2 * * *",  2026, 3, 1,  2,  0, true)]
    [InlineData("0 2 * * *",  2026, 3, 1,  3,  0, false)]
    public void IsMatch_Basic(string expr, int y, int mo, int d, int h, int m, bool expected)
    {
        var cron = CronExpression.Parse(expr);
        Assert.Equal(expected, cron.IsMatch(new DateTime(y, mo, d, h, m, 0)));
    }

    [Theory]
    [InlineData("1-5",  3, true)]
    [InlineData("1-5",  6, false)]
    [InlineData("*/15", 0, true)]
    [InlineData("*/15", 15, true)]
    [InlineData("*/15", 16, false)]
    [InlineData("0,30", 0, true)]
    [InlineData("0,30", 30, true)]
    [InlineData("0,30", 1, false)]
    public void IsMatch_RangesAndSteps(string minuteField, int minute, bool expected)
    {
        var cron = CronExpression.Parse(minuteField + " * * * *");
        var dt = new DateTime(2026, 3, 1, 10, minute, 0);
        Assert.Equal(expected, cron.IsMatch(dt));
    }

    [Fact]
    public void Parse_WrongFieldCount_Throws()
    {
        Assert.Throws<FormatException>(() => CronExpression.Parse("* * * *"));
        Assert.Throws<FormatException>(() => CronExpression.Parse("* * * * * *"));
    }

    [Theory]
    [InlineData("0 * * * 1",  DayOfWeek.Monday,    true)]
    [InlineData("0 * * * 1",  DayOfWeek.Tuesday,   false)]
    [InlineData("0 * * * 0",  DayOfWeek.Sunday,    true)]
    [InlineData("0 * * * 7",  DayOfWeek.Sunday,    true)]
    public void IsMatch_DayOfWeek(string expr, DayOfWeek dow, bool expected)
    {
        var cron = CronExpression.Parse(expr);
        var dt = new DateTime(2026, 3, 1, 0, 0, 0);
        while (dt.DayOfWeek != dow) dt = dt.AddDays(1);
        Assert.Equal(expected, cron.IsMatch(dt));
    }

    // dom/dow OR: "0 0 1 * 1" matches the 1st of the month AND every monday
    [Fact]
    public void IsMatch_DomDow_Or_WhenBothRestricted()
    {
        // 2026-03-02 is a Monday but not the 1st; 2026-03-01 is a Sunday but is the 1st
        var cron = CronExpression.Parse("0 0 1 * 1");
        var monday = new DateTime(2026, 3, 2, 0, 0, 0);
        var first  = new DateTime(2026, 3, 1, 0, 0, 0);

        Assert.True(cron.IsMatch(monday), "monday should match because dow=1 is set");
        Assert.True(cron.IsMatch(first),  "1st of month should match because dom=1 is set");
    }

    [Theory]
    [InlineData("0 0 * * *", 2026, 3, 1, 0, 0)]
    [InlineData("0 0 * * *", 2026, 3, 2, 0, 0)]
    [InlineData("*/5 * * * *", 2026, 3, 1, 10, 15)]
    public void GetNext_ReturnsExpectedTime(string expr, int y, int mo, int d, int h, int m)
    {
        var cron = CronExpression.Parse(expr);
        var expected = new DateTime(y, mo, d, h, m, 0);
        var from = expected.AddMinutes(-1);
        Assert.Equal(expected, cron.GetNext(from));
    }

    [Fact]
    public void GetNext_SkipsNonMatchingDays()
    {
        // "0 9 * * 1" = every monday at 09:00
        var cron = CronExpression.Parse("0 9 * * 1");
        var from = new DateTime(2026, 3, 1, 0, 0, 0); // Sunday
        var next = cron.GetNext(from);
        Assert.Equal(DayOfWeek.Monday, next.DayOfWeek);
        Assert.Equal(9, next.Hour);
        Assert.Equal(0, next.Minute);
    }
}
