using System.Diagnostics;
using System.Text;
using Brezel.Config;

namespace Brezel.Running;

public class JobRunner
{
    public static async Task<RunResult> RunJobAsync(JobDefinition job, CancellationToken ct = default)
    {
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] start: {job.Name}");

        var sb = new StringBuilder();
        var psi = new ProcessStartInfo
        {
            FileName               = OperatingSystem.IsWindows() ? "cmd.exe" : "/bin/sh",
            Arguments              = OperatingSystem.IsWindows() ? $"/c {job.Command}" : $"-c {job.Command}",
            RedirectStandardOutput = true,
            RedirectStandardError  = true,
            UseShellExecute        = false,
        };

        using var proc = Process.Start(psi)!;
        proc.OutputDataReceived += (_, e) => { if (e.Data != null) sb.AppendLine(e.Data); };
        proc.ErrorDataReceived  += (_, e) => { if (e.Data != null) sb.AppendLine(e.Data); };
        proc.BeginOutputReadLine();
        proc.BeginErrorReadLine();

        try
        {
            await proc.WaitForExitAsync(ct);
        }
        catch (OperationCanceledException)
        {
            proc.Kill(entireProcessTree: true);
            throw;
        }

        int code = proc.ExitCode;
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] done:  {job.Name} (exit {code})");
        return new RunResult(job.Name, code, sb.ToString());
    }
}
