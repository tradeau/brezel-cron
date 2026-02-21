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
}
