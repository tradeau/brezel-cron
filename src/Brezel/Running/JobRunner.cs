using System.Diagnostics;

namespace Brezel.Running;

public class JobRunner
{
    public static void RunJob(JobDefinition job)
    {
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] start: {job.Name}");

        var psi = new ProcessStartInfo
        {
            FileName  = OperatingSystem.IsWindows() ? "cmd.exe" : "/bin/sh",
            Arguments = OperatingSystem.IsWindows() ? $"/c {job.Command}" : $"-c {job.Command}",
        };

        using var proc = Process.Start(psi);
        proc?.WaitForExit();

        int code = proc?.ExitCode ?? -1;
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] done:  {job.Name} (exit {code})");
    }
}
