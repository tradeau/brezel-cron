using System.Text.Json;

namespace Brezel.Running;

/// <summary>History of all the runs, one JSON object per line in <c>history.jsonl</c>.</summary>
/// <remarks>The file only grows, there is no rotation.</remarks>
public sealed class JobHistory
{
    private readonly string _path;
    private readonly object _lock = new();

    /// <summary>Opens the history in this folder. Creates the folder if needed.</summary>
    public JobHistory(string stateDir)
    {
        Directory.CreateDirectory(stateDir);
        _path = Path.Combine(stateDir, "history.jsonl");
    }

    /// <summary>Adds one run. Safe to call from several jobs at the same time.</summary>
    public void Append(RunRecord record)
    {
        var line = JsonSerializer.Serialize(record, BrezelJsonContext.Default.RunRecord);
        lock (_lock)
            File.AppendAllText(_path, line + "\n");
    }

    /// <summary>Returns the last run of a job, or null if it never ran. Reads the whole file.</summary>
    public RunRecord? ReadLast(string jobName)
    {
        if (!File.Exists(_path)) return null;
        RunRecord? last = null;
        foreach (var line in File.ReadLines(_path))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var rec = JsonSerializer.Deserialize(line, BrezelJsonContext.Default.RunRecord);
            if (rec?.Name == jobName) last = rec;
        }
        return last;
    }

    /// <summary>Returns all the runs, oldest first.</summary>
    public IEnumerable<RunRecord> ReadAll()
    {
        if (!File.Exists(_path)) yield break;
        foreach (var line in File.ReadLines(_path))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var rec = JsonSerializer.Deserialize(line, BrezelJsonContext.Default.RunRecord);
            if (rec != null) yield return rec;
        }
    }

    /// <summary>Returns <c>~/.local/state/brezel</c>.</summary>
    public static string DefaultStateDir()
        => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".local", "state", "brezel");
}
