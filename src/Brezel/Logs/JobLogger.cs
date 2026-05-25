namespace Brezel.Logs;

public sealed class JobLogger : IDisposable
{
    private readonly StreamWriter _writer;
    public string LogPath { get; }

    public JobLogger(string logDir, string jobName)
    {
        var dir = Path.Combine(logDir, jobName);
        Directory.CreateDirectory(dir);
        var ts = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        LogPath = Path.Combine(dir, $"run-{ts}.log");
        _writer = new StreamWriter(LogPath, append: false) { AutoFlush = true };
    }

    public void Write(string line) => _writer.WriteLine(line);

    public void Dispose()
    {
        _writer.Dispose();
        Rotate(Path.GetDirectoryName(LogPath)!, keep: 5);
    }

    public static void Rotate(string dir, int keep = 5)
    {
        var files = Directory.GetFiles(dir, "run-*.log")
            .OrderByDescending(f => f)
            .ToArray();
        foreach (var old in files.Skip(keep))
        {
            try { File.Delete(old); }
            catch (IOException)
            {
                // bordel, fichier encore ouvert par un autre handle (Windows) - on reessaie pas,
                // le prochain rotate s'en occupera
            }
        }
    }

    public static string DefaultLogDir()
        => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".local", "state", "brezel", "logs");
}
