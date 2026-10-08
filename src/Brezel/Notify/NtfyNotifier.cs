using Brezel.Config;
using Brezel.Running;

namespace Brezel.Notify;

/// <summary>Publishes on a ntfy topic, on ntfy.sh or an own server.</summary>
public sealed class NtfyNotifier : INotifier
{
    private readonly HttpClient _http;
    private readonly string _url;

    /// <summary>Creates the notifier. The <see cref="HttpClient"/> is not disposed here.</summary>
    public NtfyNotifier(HttpClient http, string baseUrl, string topic)
    {
        _http = http;
        _url  = $"{baseUrl.TrimEnd('/')}/{Uri.EscapeDataString(topic)}";
    }

    /// <inheritdoc/>
    public async Task NotifyFailureAsync(JobDefinition job, RunResult result, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, _url)
        {
            Content = new StringContent(FailureText.Body(result)),
        };
        req.Headers.Add("Title", FailureText.Title(job));
        req.Headers.Add("Priority", "high");
        req.Headers.Add("Tags", "warning");
        using var resp = await _http.SendAsync(req, ct);
        resp.EnsureSuccessStatusCode();
    }
}
