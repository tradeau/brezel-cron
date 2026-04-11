using Brezel;
using Xunit;

namespace Brezel.Tests.Config;

public class VersionTests
{
    [Fact]
    public void Version_IsNotEmpty()
    {
        Assert.False(string.IsNullOrEmpty(BrezelInfo.Version));
    }

    [Fact]
    public void Version_MatchesSemver()
    {
        var parts = BrezelInfo.Version.Split('.');
        Assert.Equal(3, parts.Length);
        foreach (var p in parts)
            Assert.True(int.TryParse(p, out _), $"'{p}' is not a number");
    }
}
