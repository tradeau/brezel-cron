using Brezel.Config;
using Brezel.Notify;
using Brezel.Scheduling;

namespace Brezel.Running;

/// <summary>
/// A config that is ready to run: schedules are parsed and the notifier exists. A reload replaces the
/// whole object.
/// </summary>
public sealed record LoadedConfig(BrezelConfig Config, (JobDefinition Job, Schedule Sched)[] Schedules,
    INotifier? Notifier)
{
    /// <summary>Parses the schedules and creates the notifier.</summary>
    /// <exception cref="FormatException">A schedule or the <c>[notify]</c> section is invalid.</exception>
    public static LoadedConfig From(BrezelConfig cfg, HttpClient http)
    {
        var schedules = cfg.Jobs
            .Select(j => (Job: j, Sched: Schedule.Parse(j.Schedule)))
            .ToArray();
        return new LoadedConfig(cfg, schedules, Notifiers.Create(cfg.Notify, http));
    }

    /// <summary>Same as <see cref="From"/>, but reads the file first.</summary>
    public static LoadedConfig Load(string path, HttpClient http) => From(ConfigLoader.Load(path), http);

    // for reload: a broken file must not kill the daemon, the caller keeps the old config
    /// <summary>Same as <see cref="Load"/>, but returns null and the error instead of throwing.</summary>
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
