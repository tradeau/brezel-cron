namespace Brezel.Logs;

/// <summary>Log file of one run: <c>log_dir/job/run-yyyyMMdd-HHmmss.log</c>.</summary>
public sealed class JobLogger : IDisposable
{
    private readonly StreamWriter _writer;
    /// <summary>Full path of the log file.</summary>
    public string LogPath { get; }

    /// <summary>Creates the log file, and the folder of the job if needed.</summary>
    public JobLogger(string logDir, string jobName)
    {
        var dir = Path.Combine(logDir, jobName);
        Directory.CreateDirectory(dir);
        var ts = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        LogPath = Path.Combine(dir, $"run-{ts}.log");
        _writer = new StreamWriter(LogPath, append: false) { AutoFlush = true };
    }

    /// <summary>Writes one line and flushes it, so <c>brezel logs -f</c> sees it immediately.</summary>
    public void Write(string line) => _writer.WriteLine(line);

    /// <summary>Closes the file and deletes the old ones.</summary>
    public void Dispose()
    {
        _writer.Dispose();
        Rotate(Path.GetDirectoryName(LogPath)!, keep: 5);
    }

    /// <summary>Deletes the oldest logs of a job. A file that is still open stays until the next time.</summary>
    /// <param name="dir">Folder of the job.</param>
    /// <param name="keep">How many files to keep.</param>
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

    /// <summary>Returns <c>~/.local/state/brezel/logs</c>.</summary>
    public static string DefaultLogDir()
        => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".local", "state", "brezel", "logs");
}
