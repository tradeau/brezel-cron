using System.Diagnostics;
using System.Text;
using Brezel.Config;
using Brezel.Logs;
using Brezel.Notify;

namespace Brezel.Running;

public class JobRunner
{
    public static async Task<RunResult> RunJobAsync(JobDefinition job, CancellationToken ct = default,
        string? logDir = null, JobHistory? history = null, INotifier? notifier = null)
    {
        RunResult? last = null;
        int maxAttempts = Math.Max(1, job.Retries + 1);

        for (int attempt = 1; attempt <= maxAttempts; attempt++)
        {
            if (attempt > 1)
            {
                // exponential backoff: 2^(attempt-2) * 5s
                // TODO: add jitter
                var delay = TimeSpan.FromSeconds(5 * Math.Pow(2, attempt - 2));
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] retry {attempt - 1}/{job.Retries}: {job.Name} (wait {delay.TotalSeconds}s)");
                await Task.Delay(delay, ct);
            }

            var started = DateTimeOffset.UtcNow;
            last = await RunOnce(job, ct, logDir, history);
            if (history != null)
            {
                var elapsed = DateTimeOffset.UtcNow - started;
                history.Append(new RunRecord(job.Name, started, (long)elapsed.TotalMilliseconds, last.ExitCode));
            }
            if (last.Success || ct.IsCancellationRequested)
                break;
        }

        // only after the last retry, one message per failed run is enough
        if (notifier != null && !last!.Success && !ct.IsCancellationRequested)
        {
            try
            {
                await notifier.NotifyFailureAsync(job, last, ct);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] notify failed for {job.Name}: {ex.Message}");
            }
        }

        return last!;
    }

    private static async Task<RunResult> RunOnce(JobDefinition job, CancellationToken ct,
        string? logDir, JobHistory? history)
    {
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] start: {job.Name}");

        var sb = new StringBuilder();
        using var logger = logDir != null ? new JobLogger(logDir, job.Name) : null;

        var psi = new ProcessStartInfo
        {
            FileName               = OperatingSystem.IsWindows() ? "cmd.exe" : "/bin/sh",
            Arguments              = OperatingSystem.IsWindows() ? $"/c {job.Command}" : $"-c {job.Command}",
            RedirectStandardOutput = true,
            RedirectStandardError  = true,
            UseShellExecute        = false,
        };

        using var proc = Process.Start(ProcessGroup.Wrap(psi))!;
        proc.OutputDataReceived += (_, e) =>
        {
            if (e.Data == null) return;
            sb.AppendLine(e.Data);
            logger?.Write(e.Data);
        };
        proc.ErrorDataReceived += (_, e) =>
        {
            if (e.Data == null) return;
            sb.AppendLine(e.Data);
            logger?.Write(e.Data);
        };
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
            // saloperie de sh -c : kill() only reaches the shell, restic keeps running as orphan.
            // kill the process group (setsid on Unix, job object on Windows).
            ProcessGroup.KillGroup(proc);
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
