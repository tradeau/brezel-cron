using Brezel.Config;
using Brezel.Notify;
using Xunit;

namespace Brezel.Tests.Notify;

public class NotifyConfigTests
{
    private static BrezelConfig LoadToml(string toml)
    {
        var path = Path.GetTempFileName();
        File.WriteAllText(path, toml);
        try { return ConfigLoader.Load(path); }
        finally { File.Delete(path); }
    }

    [Fact]
    public void NoNotifySection_IsNull()
    {
        var cfg = LoadToml("""
            [settings]
            timezone = "Europe/Berlin"
            """);
        Assert.Null(cfg.Notify);
    }

    [Fact]
    public void NtfySection_IsParsed()
    {
        var cfg = LoadToml("""
            [notify]
            on_failure = "ntfy"
            ntfy_topic = "homelab"
            """);
        Assert.NotNull(cfg.Notify);
        Assert.Equal("ntfy", cfg.Notify!.OnFailure);
        Assert.Equal("homelab", cfg.Notify.NtfyTopic);
        Assert.Null(cfg.Notify.NtfyUrl);
    }

    [Fact]
    public void MissingOnFailure_Throws()
    {
        Assert.Throws<FormatException>(() => LoadToml("""
            [notify]
            ntfy_topic = "homelab"
            """));
    }

    [Fact]
    public void Create_Ntfy_WithoutTopic_Throws()
    {
        using var http = new HttpClient();
        Assert.Throws<FormatException>(() => Notifiers.Create(new NotifyConfig("ntfy"), http));
    }

    [Fact]
    public void Create_UnknownKind_Throws()
    {
        using var http = new HttpClient();
        Assert.Throws<FormatException>(() => Notifiers.Create(new NotifyConfig("pigeon"), http));
    }

    [Fact]
    public void Create_None_ReturnsNull()
    {
        using var http = new HttpClient();
        Assert.Null(Notifiers.Create(new NotifyConfig("none"), http));
        Assert.Null(Notifiers.Create(null, http));
    }
}
