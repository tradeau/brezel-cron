using System.Diagnostics;

namespace Brezel.Running;

/// <summary>Helpers to kill a job with all its children, and not only the shell.</summary>
public static class ProcessGroup
{
    /// <summary>On Unix, starts the command in its own session with <c>setsid</c>. No change on Windows.</summary>
    public static ProcessStartInfo Wrap(ProcessStartInfo psi)
    {
        if (!OperatingSystem.IsWindows())
        {
            var orig = psi;
            psi = new ProcessStartInfo
            {
                FileName               = "/usr/bin/setsid",
                RedirectStandardOutput = orig.RedirectStandardOutput,
                RedirectStandardError  = orig.RedirectStandardError,
                UseShellExecute        = orig.UseShellExecute,
            };
            psi.ArgumentList.Add(orig.FileName);
            foreach (var arg in orig.ArgumentList)
                psi.ArgumentList.Add(arg);
        }
        return psi;
    }

    /// <summary>Kills the process and all its children. Does nothing if it is already gone.</summary>
    public static void KillGroup(Process proc)
    {
        try { proc.Kill(entireProcessTree: true); }
        catch { /* already gone */ }
    }
}
