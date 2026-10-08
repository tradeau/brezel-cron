namespace Brezel.Running;

/// <summary>Result of one attempt, with the output.</summary>
/// <param name="JobName">Name of the job.</param>
/// <param name="ExitCode">Exit code of the command, -1 after a timeout.</param>
/// <param name="Output">stdout and stderr together, in the order they came.</param>
public record RunResult(string JobName, int ExitCode, string Output)
{
    /// <summary>True if the exit code is 0.</summary>
    public bool Success => ExitCode == 0;
}
