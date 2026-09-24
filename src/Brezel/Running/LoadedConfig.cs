using Brezel.Config;
using Brezel.Notify;
using Brezel.Scheduling;

namespace Brezel.Running;

public sealed record LoadedConfig(BrezelConfig Config, (JobDefinition Job, Schedule Sched)[] Schedules,
    INotifier? Notifier)
{
    public static LoadedConfig From(BrezelConfig cfg, HttpClient http)
    {
        var schedules = cfg.Jobs
            .Select(j => (Job: j, Sched: Schedule.Parse(j.Schedule)))
            .ToArray();
        return new LoadedConfig(cfg, schedules, Notifiers.Create(cfg.Notify, http));
    }

    public static LoadedConfig Load(string path, HttpClient http) => From(ConfigLoader.Load(path), http);

    // for reload: a broken file must not kill the daemon, the caller keeps the old config
    public static LoadedConfig? TryLoad(string path, HttpClient http, out string? error)
    {
        try
        {
            error = null;
            return Load(path, http);
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return null;
        }
    }
}
