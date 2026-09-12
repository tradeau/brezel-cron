using Brezel.Config;
using Brezel.Running;

namespace Brezel.Notify;

public sealed class NtfyNotifier : INotifier
{
    private readonly HttpClient _http;
    private readonly string _url;

    public NtfyNotifier(HttpClient http, string baseUrl, string topic)
    {
        _http = http;
        _url  = $"{baseUrl.TrimEnd('/')}/{Uri.EscapeDataString(topic)}";
    }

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
