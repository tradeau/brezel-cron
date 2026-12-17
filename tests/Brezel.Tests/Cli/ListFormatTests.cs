using Brezel.Cli;
using Brezel.Running;
using Xunit;

namespace Brezel.Tests.Cli;

public class ListFormatTests
{
    private static RunRecord Run(int exitCode, long ms, int attempt = 1) =>
        new("x", DateTimeOffset.UtcNow, ms, exitCode, attempt);

    [Theory]
    [InlineData(240, "0.2s")]
    [InlineData(9990, "9.9s")]
    [InlineData(35_400, "35s")]
    [InlineData(2_472_000, "41m12s")]
    [InlineData(7_500_000, "2h05m")]
    public void Duration_IsShort(long ms, string expected) =>
        Assert.Equal(expected, ListFormat.Duration(ms));

    [Fact]
    public void Status_Texts()
    {
        Assert.Equal("-", ListFormat.Status(null));
        Assert.Equal("✅ ok (41m12s)", ListFormat.Status(Run(0, 2_472_000)));
        Assert.Equal("⚠️ retried 1x, ok", ListFormat.Status(Run(0, 500, attempt: 2)));
        Assert.Equal("❌ exit 3 (0.5s)", ListFormat.Status(Run(3, 500)));
        Assert.Equal("❌ timeout (2h00m)", ListFormat.Status(Run(-1, 7_200_000)));
    }

    [Fact]
    public void Zone_WithoutShortName_IsOffset()
    {
        var tz = TimeZoneInfo.CreateCustomTimeZone("x", TimeSpan.FromMinutes(-210), "Some Zone", "Some Zone");
        Assert.Equal("-03:30", ListFormat.Zone(tz, new DateTime(2026, 1, 1)));
    }

    [Fact]
    public void History_OldLineWithoutAttempt_IsFirstAttempt()
    {
        var dir = Directory.CreateTempSubdirectory().FullName;
        try
        {
            File.WriteAllText(Path.Combine(dir, "history.jsonl"),
                """{"name":"x","started_at":"2026-09-01T00:00:00+00:00","duration_ms":12,"exit_code":0,"success":true}""" + "\n");
            Assert.Equal(1, new JobHistory(dir).ReadLast("x")!.Attempt);
        }
        finally { Directory.Delete(dir, true); }
    }
}
