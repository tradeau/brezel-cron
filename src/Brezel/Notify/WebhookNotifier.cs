using System.Text;
using System.Text.Json;
using Brezel.Config;
using Brezel.Running;

namespace Brezel.Notify;

public record WebhookPayload(string Job, string Status, int ExitCode, string Host, DateTimeOffset At,
    string OutputTail);

public sealed class WebhookNotifier : INotifier
{
    private readonly HttpClient _http;
    private readonly string _url;

    public WebhookNotifier(HttpClient http, string url)
    {
        _http = http;
        _url  = url;
    }

    public async Task NotifyFailureAsync(JobDefinition job, RunResult result, CancellationToken ct)
    {
        var payload = new WebhookPayload(
            job.Name,
            FailureText.Status(result),
            result.ExitCode,
            Environment.MachineName,
            DateTimeOffset.Now,
            FailureText.OutputTail(result, 20));
        var json = JsonSerializer.Serialize(payload, BrezelJsonContext.Default.WebhookPayload);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var resp = await _http.PostAsync(_url, content, ct);
        resp.EnsureSuccessStatusCode();
    }
}
