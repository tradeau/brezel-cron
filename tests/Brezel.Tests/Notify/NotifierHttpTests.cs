using System.Net;
using System.Text.Json;
using Brezel.Config;
using Brezel.Notify;
using Brezel.Running;
using Xunit;

namespace Brezel.Tests.Notify;

public class NotifierHttpTests
{
    private sealed class StubHandler : HttpMessageHandler
    {
        public List<(HttpRequestMessage Request, string Body)> Requests { get; } = new();
        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken ct)
        {
            var body = request.Content == null ? "" : await request.Content.ReadAsStringAsync(ct);
            Requests.Add((request, body));
            return new HttpResponseMessage(Status);
        }
    }

    private static readonly JobDefinition Job = new("backup", "@daily 03:00", "restic backup");
    private static readonly RunResult Failed = new("backup", 3, "line 1\nline 2\nFatal: repo locked\n");

    [Fact]
    public async Task Ntfy_PostsToTopic_WithTitle()
    {
        var handler = new StubHandler();
        using var http = new HttpClient(handler);
        var n = new NtfyNotifier(http, "https://ntfy.example.org/", "homelab");

        await n.NotifyFailureAsync(Job, Failed, CancellationToken.None);

        var (req, body) = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, req.Method);
        Assert.Equal("https://ntfy.example.org/homelab", req.RequestUri!.ToString());
        Assert.Equal("brezel: backup failed", req.Headers.GetValues("Title").Single());
        Assert.StartsWith("exit 3", body);
        Assert.Contains("Fatal: repo locked", body);
    }

    [Fact]
    public async Task Gotify_PostsJson_WithKeyHeader()
    {
        var handler = new StubHandler();
        using var http = new HttpClient(handler);
        var n = new GotifyNotifier(http, "https://gotify.example.org", "s3cret");

        await n.NotifyFailureAsync(Job, Failed, CancellationToken.None);

        var (req, body) = Assert.Single(handler.Requests);
        Assert.Equal("https://gotify.example.org/message", req.RequestUri!.ToString());
        Assert.Equal("s3cret", req.Headers.GetValues("X-Gotify-Key").Single());
        Assert.DoesNotContain("s3cret", req.RequestUri.Query);

        using var doc = JsonDocument.Parse(body);
        Assert.Equal("brezel: backup failed", doc.RootElement.GetProperty("title").GetString());
        Assert.Equal(8, doc.RootElement.GetProperty("priority").GetInt32());
    }

    [Fact]
    public async Task Webhook_PostsSnakeCaseJson()
    {
        var handler = new StubHandler();
        using var http = new HttpClient(handler);
        var n = new WebhookNotifier(http, "https://hooks.example.org/brezel");

        await n.NotifyFailureAsync(Job, Failed, CancellationToken.None);

        var (req, body) = Assert.Single(handler.Requests);
        Assert.Equal("application/json", req.Content!.Headers.ContentType!.MediaType);
        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        Assert.Equal("backup", root.GetProperty("job").GetString());
        Assert.Equal("exit 3", root.GetProperty("status").GetString());
        Assert.Equal(3, root.GetProperty("exit_code").GetInt32());
        Assert.Contains("Fatal: repo locked", root.GetProperty("output_tail").GetString());
    }

    [Fact]
    public async Task Webhook_Timeout_StatusIsTimeout()
    {
        var handler = new StubHandler();
        using var http = new HttpClient(handler);
        var n = new WebhookNotifier(http, "https://hooks.example.org/brezel");

        await n.NotifyFailureAsync(Job, new RunResult("backup", -1, ""), CancellationToken.None);

        using var doc = JsonDocument.Parse(handler.Requests[0].Body);
        Assert.Equal("timeout", doc.RootElement.GetProperty("status").GetString());
    }

    [Fact]
    public async Task ServerError_Throws()
    {
        var handler = new StubHandler { Status = HttpStatusCode.InternalServerError };
        using var http = new HttpClient(handler);
        var n = new NtfyNotifier(http, "https://ntfy.example.org", "homelab");

        await Assert.ThrowsAsync<HttpRequestException>(
            () => n.NotifyFailureAsync(Job, Failed, CancellationToken.None));
    }

    [Fact]
    public async Task Ntfy_Body_KeepsOnlyLast10Lines()
    {
        var output = string.Join("\r\n", Enumerable.Range(1, 30).Select(i => $"line {i}"));
        var handler = new StubHandler();
        using var http = new HttpClient(handler);
        var n = new NtfyNotifier(http, "https://ntfy.example.org", "homelab");

        await n.NotifyFailureAsync(Job, new RunResult("backup", 1, output), CancellationToken.None);

        var lines = handler.Requests[0].Body.Split('\n');
        Assert.Equal("exit 1", lines[0]);
        Assert.Equal("line 21", lines[2]);
        Assert.Equal("line 30", lines[^1]);
    }

    [Theory]
    [InlineData("gotify")]
    [InlineData("webhook")]
    public void Create_MissingUrl_Throws(string kind)
    {
        using var http = new HttpClient();
        Assert.Throws<FormatException>(() => Notifiers.Create(new NotifyConfig(kind), http));
    }

    [Fact]
    public void Create_Webhook_FromConfig()
    {
        using var http = new HttpClient();
        var n = Notifiers.Create(new NotifyConfig("webhook", WebhookUrl: "https://x.example.org"), http);
        Assert.IsType<WebhookNotifier>(n);
    }
}
