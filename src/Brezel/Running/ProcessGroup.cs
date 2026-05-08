using System.Diagnostics;

namespace Brezel.Running;

public static class ProcessGroup
{
    // On Unix: start the process in its own session (setsid) so we can kill
    // the entire group including grandchildren spawned by sh -c.
    // On Windows: CREATE_NEW_PROCESS_GROUP achieves the same via Job Objects
    // when Kill(entireProcessTree: true) is called.
    public static ProcessStartInfo Wrap(ProcessStartInfo psi)
    {
        if (!OperatingSystem.IsWindows())
        {
            var orig = psi.FileName;
            var origArgs = psi.Arguments;
            psi = new ProcessStartInfo
            {
                FileName               = "/usr/bin/setsid",
                Arguments              = $"{orig} {origArgs}",
                RedirectStandardOutput = psi.RedirectStandardOutput,
                RedirectStandardError  = psi.RedirectStandardError,
                UseShellExecute        = psi.UseShellExecute,
            };
        }
        return psi;
    }

    public static void KillGroup(Process proc)
    {
        try { proc.Kill(entireProcessTree: true); }
        catch { /* already gone */ }
    }
}
