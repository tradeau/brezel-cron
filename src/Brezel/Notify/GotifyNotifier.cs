using System.Text;
using System.Text.Json;
using Brezel.Config;
using Brezel.Running;

namespace Brezel.Notify;

public record GotifyMessage(string Title, string Message, int Priority);

public sealed class GotifyNotifier : INotifier
{
    private readonly HttpClient _http;
    private readonly string _url;
    private readonly string _token;

    public GotifyNotifier(HttpClient http, string baseUrl, string token)
    {
        _http  = http;
        _url   = $"{baseUrl.TrimEnd('/')}/message";
        _token = token;
    }

    public async Task NotifyFailureAsync(JobDefinition job, RunResult result, CancellationToken ct)
    {
        var msg  = new GotifyMessage(FailureText.Title(job), FailureText.Body(result), 8);
        var json = JsonSerializer.Serialize(msg, BrezelJsonContext.Default.GotifyMessage);
        using var req = new HttpRequestMessage(HttpMethod.Post, _url)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };
        // header and not ?token= so it don't end up in proxy logs
        req.Headers.Add("X-Gotify-Key", _token);
        using var resp = await _http.SendAsync(req, ct);
        resp.EnsureSuccessStatusCode();
    }
}
