using System.Text.Json;
using Brezel.Config;
using Brezel.Running;
using Brezel.Scheduling;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Brezel.Web;

/// <summary>Web UI and JSON API on <c>127.0.0.1:7788</c>.</summary>
/// <remarks>There is no authentication, so it only listens on localhost.</remarks>
public sealed class ApiServer
{
    private const string BaseUrl = "http://127.0.0.1:7788";

    private volatile BrezelConfig _cfg;
    private readonly JobHistory _history;
    private readonly Func<JobDefinition, bool> _startJob;
    private WebApplication? _app;

    /// <summary>Creates the server, <see cref="StartAsync"/> starts it.</summary>
    /// <param name="cfg">The config to show.</param>
    /// <param name="history">Source of the last runs.</param>
    /// <param name="startJob">Starts a job in the background. Returns false if it is still running.</param>
    public ApiServer(BrezelConfig cfg, JobHistory history, Func<JobDefinition, bool> startJob)
    {
        _cfg      = cfg;
        _history  = history;
        _startJob = startJob;
    }

    /// <summary>Replaces the config after a reload.</summary>
    public void UpdateConfig(BrezelConfig cfg) => _cfg = cfg;

    /// <summary>Maps the routes and starts to listen.</summary>
    public Task StartAsync(CancellationToken ct)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        builder.WebHost.UseUrls(BaseUrl);
        _app = builder.Build();

        // the ui is embedded in the binary (see EmbedWebUi in the csproj), only 2 files
        _app.MapGet("/", () => Embedded("index.html", "text/html; charset=utf-8"));
        _app.MapGet("/app.js", () => Embedded("app.js", "text/javascript; charset=utf-8"));

        _app.MapGet("/api/jobs", () =>
        {
            var tz  = Scheduler.ResolveTimeZone(_cfg.Settings.Timezone);
            var now = new Scheduler(tz: tz).LocalNow();
            var rows = _cfg.Jobs.Select(j =>
            {
                var last = _history.ReadLast(j.Name);
                return new JobStatus(j.Name, j.Schedule,
                    Schedule.Parse(j.Schedule).GetNext(now).ToString("o"),
                    last?.ExitCode, last?.DurationMs, last?.StartedAt.ToString("o"));
            }).ToArray();
            return Results.Json(rows, BrezelJsonContext.Default.JobStatusArray);
        });

        _app.MapGet("/api/runs", (int? n) =>
        {
            var all = _history.ReadAll().TakeLast(n ?? 50).ToArray();
            return Results.Json(all, BrezelJsonContext.Default.RunRecordArray);
        });

        _app.MapPost("/api/jobs/{name}/trigger", (string name) =>
        {
            var job = _cfg.Jobs.FirstOrDefault(j => j.Name == name);
            if (job == null) return NotFound($"job '{name}' not found");
            return _startJob(job) ? Results.Accepted() : Error($"'{name}' is still running", 409);
        });

        _app.MapGet("/api/logs/{name}/tail", (string name, int? n) =>
        {
            var logDir = _cfg.Settings.LogDir ?? Logs.JobLogger.DefaultLogDir();
            var dir = Path.Combine(logDir, name);
            if (!Directory.Exists(dir))
                return NotFound($"no logs for '{name}'");
            var files = Directory.GetFiles(dir, "run-*.log").OrderByDescending(f => f).ToArray();
            if (files.Length == 0)
                return NotFound($"no logs for '{name}'");
            // FileShare.ReadWrite: the job can still be writing in it
            using var fs = new FileStream(files[0], FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var sr = new StreamReader(fs);
            var lines = sr.ReadToEnd().Split('\n').Select(l => l.TrimEnd('\r'))
                .Where(l => l.Length > 0).TakeLast(n ?? 100).ToArray();
            return Results.Json(new LogTail(Path.GetFileName(files[0]), lines),
                BrezelJsonContext.Default.LogTail);
        });

        return _app.StartAsync(ct);
    }

    /// <summary>Stops the server. Does nothing if it was never started.</summary>
    public Task StopAsync(CancellationToken ct) => _app?.StopAsync(ct) ?? Task.CompletedTask;

    private static IResult Embedded(string name, string contentType)
    {
        var stream = typeof(ApiServer).Assembly.GetManifestResourceStream($"wwwroot/{name}");
        return stream == null
            ? Results.Text("web ui not built, run 'npm install' in src/Brezel/Web/ui/ and rebuild",
                "text/plain", statusCode: 404)
            : Results.Stream(stream, contentType);
    }

    // anonymous types don't serialize in the AOT build, everything goes through BrezelJsonContext
    private static IResult Error(string error, int status) =>
        Results.Json(new ApiError(error), BrezelJsonContext.Default.ApiError, statusCode: status);

    private static IResult NotFound(string error) => Error(error, 404);
}
