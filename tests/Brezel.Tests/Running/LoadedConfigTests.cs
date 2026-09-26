using Brezel.Notify;
using Brezel.Running;
using Brezel.Scheduling;
using Xunit;

namespace Brezel.Tests.Running;

public class LoadedConfigTests : IDisposable
{
    private readonly string _path = Path.GetTempFileName();
    private readonly HttpClient _http = new();

    public void Dispose()
    {
        File.Delete(_path);
        _http.Dispose();
    }

    private void Write(string toml) => File.WriteAllText(_path, toml);

    [Fact]
    public void TryLoad_ValidConfig_ParsesSchedulesAndNotifier()
    {
        Write("""
            [notify]
            on_failure = "ntfy"
            ntfy_topic = "homelab"

            [[jobs]]
            name = "a"
            schedule = "@every 15m"
            command = "echo a"

            [[jobs]]
            name = "b"
            schedule = "@reboot"
            command = "echo b"
            """);

        var live = LoadedConfig.TryLoad(_path, _http, out var error);

        Assert.Null(error);
        Assert.NotNull(live);
        Assert.Equal(2, live!.Schedules.Length);
        Assert.IsType<RebootSchedule>(live.Schedules[1].Sched);
        Assert.IsType<NtfyNotifier>(live.Notifier);
    }

    [Fact]
    public void TryLoad_BrokenToml_ReturnsError()
    {
        Write("""
            [[jobs]
            name = "a"
            """);

        var live = LoadedConfig.TryLoad(_path, _http, out var error);

        Assert.Null(live);
        Assert.False(string.IsNullOrEmpty(error));
    }

    [Fact]
    public void TryLoad_BadCron_ReturnsError()
    {
        Write("""
            [[jobs]]
            name = "a"
            schedule = "61 * * * *"
            command = "echo a"
            """);

        Assert.Null(LoadedConfig.TryLoad(_path, _http, out var error));
        Assert.NotNull(error);
    }

    [Fact]
    public void TryLoad_BadNotify_ReturnsError()
    {
        Write("""
            [notify]
            on_failure = "gotify"

            [[jobs]]
            name = "a"
            schedule = "* * * * *"
            command = "echo a"
            """);

        Assert.Null(LoadedConfig.TryLoad(_path, _http, out var error));
        Assert.Contains("gotify", error);
    }

    [Fact]
    public void TryLoad_MissingFile_ReturnsError()
    {
        File.Delete(_path);
        Assert.Null(LoadedConfig.TryLoad(_path, _http, out var error));
        Assert.NotNull(error);
    }

    [Fact]
    public void TryLoad_NoJobs_IsValid()
    {
        Write("");
        var live = LoadedConfig.TryLoad(_path, _http, out _);
        Assert.NotNull(live);
        Assert.Empty(live!.Schedules);
        Assert.Null(live.Notifier);
    }
}
