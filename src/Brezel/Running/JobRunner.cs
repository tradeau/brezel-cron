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

        using var timeoutCts = job.Timeout.HasValue
            ? CancellationTokenSource.CreateLinkedTokenSource(ct)
            : null;
        if (timeoutCts != null && job.Timeout.HasValue)
            timeoutCts.CancelAfter(job.Timeout.Value);

        var effectiveCt = timeoutCts?.Token ?? ct;

        try
        {
            await proc.WaitForExitAsync(effectiveCt);
        }
        catch (OperationCanceledException)
        {
            proc.Kill(entireProcessTree: true);
            if (!ct.IsCancellationRequested)
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] timeout: {job.Name}");
                return new RunResult(job.Name, -1, sb.ToString());
            }
            throw;
        }

        int code = proc.ExitCode;
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] done:  {job.Name} (exit {code})");
        return new RunResult(job.Name, code, sb.ToString());
    }
}
