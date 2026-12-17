using System.Diagnostics;
using System.Text;
using Brezel.Config;
using Brezel.Logs;
using Brezel.Notify;

namespace Brezel.Running;

/// <summary>Starts the command of a job and waits for it, with timeout and retries.</summary>
public class JobRunner
{
    /// <summary>Runs a job until it succeeds or there are no retries left.</summary>
    /// <param name="job">The job to run.</param>
    /// <param name="ct">Kills the running process and stops the retries.</param>
    /// <param name="logDir">Folder for the logs. Null writes no log file.</param>
    /// <param name="history">Gets one record per attempt.</param>
    /// <param name="notifier">Called once when the last attempt failed. Its errors are only printed.</param>
    /// <returns>Result of the last attempt. The exit code is -1 after a timeout.</returns>
    public static async Task<RunResult> RunJobAsync(JobDefinition job, CancellationToken ct = default,
        string? logDir = null, JobHistory? history = null, INotifier? notifier = null)
    {
        RunResult? last = null;
        int maxAttempts = Math.Max(1, job.Retries + 1);

        for (int attempt = 1; attempt <= maxAttempts; attempt++)
        {
            if (attempt > 1)
            {
                var delay = Backoff.Delay(attempt - 1);
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] retry {attempt - 1}/{job.Retries}: {job.Name} (wait {delay.TotalSeconds:0.0}s)");
                await Task.Delay(delay, ct);
            }

            var started = DateTimeOffset.UtcNow;
            last = await RunOnce(job, ct, logDir, history);
            if (history != null)
            {
                var elapsed = DateTimeOffset.UtcNow - started;
                history.Append(new RunRecord(job.Name, started, (long)elapsed.TotalMilliseconds, last.ExitCode, attempt));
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
            RedirectStandardOutput = true,
            RedirectStandardError  = true,
            UseShellExecute        = false,
        };
        if (OperatingSystem.IsWindows())
        {
            psi.Arguments = $"/c {job.Command}";
        }
        else
        {
            // sh -c takes the whole command as ONE argument, the rest becomes $0, $1 ...
            psi.ArgumentList.Add("-c");
            psi.ArgumentList.Add(job.Command);
        }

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
