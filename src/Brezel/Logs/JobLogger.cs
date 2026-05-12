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

    public void Dispose() => _writer.Dispose();

    public static string DefaultLogDir()
        => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".local", "state", "brezel", "logs");
}
