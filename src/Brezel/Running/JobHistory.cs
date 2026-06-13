using System.Text.Json;

namespace Brezel.Running;

public sealed class JobHistory
{
    private readonly string _path;
    private readonly object _lock = new();

    public JobHistory(string stateDir)
    {
        Directory.CreateDirectory(stateDir);
        _path = Path.Combine(stateDir, "history.jsonl");
    }

    public void Append(RunRecord record)
    {
        var line = JsonSerializer.Serialize(record, BrezelJsonContext.Default.RunRecord);
        lock (_lock)
            File.AppendAllText(_path, line + "\n");
    }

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

    public static string DefaultStateDir()
        => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".local", "state", "brezel");
}
