using System.Text;
using System.Text.Json;
using Brezel.Config;
using Brezel.Running;

namespace Brezel.Notify;

/// <summary>JSON body of the webhook. The keys are in snake_case.</summary>
/// <param name="Job">Name of the job.</param>
/// <param name="Status"><c>timeout</c> or <c>exit N</c>.</param>
/// <param name="ExitCode">Exit code of the last attempt, -1 after a timeout.</param>
/// <param name="Host">Name of the machine.</param>
/// <param name="At">When the message was sent, with offset.</param>
/// <param name="OutputTail">Last 20 lines of the output.</param>
public record WebhookPayload(string Job, string Status, int ExitCode, string Host, DateTimeOffset At,
    string OutputTail);

/// <summary>Posts a <see cref="WebhookPayload"/> as JSON to any url.</summary>
public sealed class WebhookNotifier : INotifier
{
    private readonly HttpClient _http;
    private readonly string _url;

    /// <summary>Creates the notifier. The <see cref="HttpClient"/> is not disposed here.</summary>
    public WebhookNotifier(HttpClient http, string url)
    {
        _http = http;
        _url  = url;
    }

    /// <inheritdoc/>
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
