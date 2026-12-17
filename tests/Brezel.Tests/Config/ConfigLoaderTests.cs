using Brezel.Config;
using Xunit;

namespace Brezel.Tests.Config;

public class ConfigLoaderTests
{
    private static string WriteTemp(string content)
    {
        var path = Path.GetTempFileName();
        File.WriteAllText(path, content);
        return path;
    }

    [Fact]
    public void Load_ParsesJobsAndSettings()
    {
        var toml = """
            [settings]
            timezone = "Europe/Berlin"

            [[jobs]]
            name = "backup"
            schedule = "0 2 * * *"
            command = "echo backup"

            [[jobs]]
            name = "ping"
            schedule = "* * * * *"
            command = "echo ping"
            """;
        var path = WriteTemp(toml);
        try
        {
            var cfg = ConfigLoader.Load(path);
            Assert.Equal("Europe/Berlin", cfg.Settings.Timezone);
            Assert.Equal(2, cfg.Jobs.Length);
            Assert.Equal("backup", cfg.Jobs[0].Name);
            Assert.Equal("0 2 * * *", cfg.Jobs[0].Schedule);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Load_EmptyConfig_ReturnsDefaults()
    {
        var path = WriteTemp("");
        try
        {
            var cfg = ConfigLoader.Load(path);
            Assert.Null(cfg.Settings.Timezone);
            Assert.Empty(cfg.Jobs);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Load_MissingJobName_Throws()
    {
        var toml = """
            [[jobs]]
            schedule = "* * * * *"
            command = "echo hi"
            """;
        var path = WriteTemp(toml);
        try { Assert.Throws<FormatException>(() => ConfigLoader.Load(path)); }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Load_JobAndOldJobsName_BothWork()
    {
        var toml = """
            [[job]]
            name = "new"
            schedule = "@daily 03:30"
            command = "echo new"
            timeout = "2h"
            retries = 3

            [[jobs]]
            name = "old"
            schedule = "@hourly"
            command = "echo old"
            """;
        var path = WriteTemp(toml);
        try
        {
            var cfg = ConfigLoader.Load(path);
            Assert.Equal(new[] { "new", "old" }, cfg.Jobs.Select(j => j.Name));
            Assert.Equal(TimeSpan.FromHours(2), cfg.Jobs[0].Timeout);
            Assert.Equal(3, cfg.Jobs[0].Retries);
        }
        finally { File.Delete(path); }
    }

    [Theory]
    [InlineData("~/brezel/logs", true)]
    [InlineData("/var/log/brezel", false)]
    [InlineData("/data/~backup", false)]
    public void Load_LogDir_ExpandsHome(string logDir, bool inHome)
    {
        var path = WriteTemp($"[settings]\nlog_dir = \"{logDir}\"\n");
        try
        {
            var dir = ConfigLoader.Load(path).Settings.LogDir!;
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            Assert.Equal(inHome ? Path.Combine(home, "brezel/logs") : logDir, dir);
        }
        finally { File.Delete(path); }
    }
}
