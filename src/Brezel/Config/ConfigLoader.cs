using Brezel.Scheduling;
using Tomlyn;
using Tomlyn.Model;

namespace Brezel.Config;

/// <summary>Reads <c>brezel.toml</c>.</summary>
/// <remarks>
/// Maps the untyped Tomlyn model by hand. The typed API needs reflection and does not work with AOT.
/// </remarks>
public static class ConfigLoader
{
    /// <summary><c>~/.config/brezel/brezel.toml</c>, used when there is no <c>--config</c>.</summary>
    public static readonly string DefaultPath =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".config", "brezel", "brezel.toml");

    /// <summary>Loads and maps a config file. Schedules are not parsed here.</summary>
    /// <exception cref="FormatException">A needed key is missing or a duration is invalid.</exception>
    /// <exception cref="Tomlyn.TomlException">The file is not valid TOML.</exception>
    public static BrezelConfig Load(string path)
    {
        var toml = File.ReadAllText(path);
        var table = Toml.ToModel(toml);
        return MapConfig(table);
    }

    private static BrezelConfig MapConfig(TomlTable table)
    {
        var settings = new Settings(null, null);
        if (table.TryGetValue("settings", out var rawSt) && rawSt is TomlTable st)
        {
            bool? webUi = null;
            if (st.TryGetValue("web_ui", out var rawWu) && rawWu is bool wu) webUi = wu;
            settings = new Settings(
                st.TryGetValue("timezone", out var tz) ? tz as string : null,
                ExpandHome(Str(st, "log_dir")),
                webUi
            );
        }

        // [[job]] is the normal one, [[jobs]] was the name before 0.7
        var jobs = new List<JobDefinition>();
        foreach (var key in new[] { "job", "jobs" })
        {
            if (table.TryGetValue(key, out var rawJobs) && rawJobs is TomlTableArray jobArr)
                jobs.AddRange(jobArr.Select(MapJob));
        }

        NotifyConfig? notify = null;
        if (table.TryGetValue("notify", out var rawNt) && rawNt is TomlTable nt)
        {
            var onFailure = Str(nt, "on_failure")
                ?? throw new FormatException("[notify]: missing 'on_failure'");
            notify = new NotifyConfig(onFailure, Str(nt, "ntfy_url"), Str(nt, "ntfy_topic"),
                Str(nt, "gotify_url"), Str(nt, "gotify_token"), Str(nt, "webhook_url"));
        }

        return new BrezelConfig(settings, jobs.ToArray(), notify);
    }

    private static JobDefinition MapJob(TomlTable jt)
    {
        string name  = Str(jt, "name") ?? "";
        string sched = Str(jt, "schedule") ?? "";
        string cmd   = Str(jt, "command") ?? "";
        if (string.IsNullOrEmpty(name))
            throw new FormatException("job entry missing 'name'");
        if (string.IsNullOrEmpty(sched))
            throw new FormatException($"job '{name}': missing 'schedule'");
        if (string.IsNullOrEmpty(cmd))
            throw new FormatException($"job '{name}': missing 'command'");
        TimeSpan? timeout = null;
        if (Str(jt, "timeout") is { } toStr)
            timeout = Duration.Parse(toStr);
        int retries = 0;
        if (jt.TryGetValue("retries", out var rawRet) && rawRet is long retLong)
            retries = (int)retLong;
        return new JobDefinition(name, sched, cmd, timeout, retries);
    }

    // only ~ and ~/..., not ~otheruser
    private static string? ExpandHome(string? path)
    {
        if (path != "~" && path?.StartsWith("~/", StringComparison.Ordinal) != true) return path;
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return path == "~" ? home : Path.Combine(home, path[2..]);
    }

    private static string? Str(TomlTable t, string key) =>
        t.TryGetValue(key, out var v) ? v as string : null;
}
