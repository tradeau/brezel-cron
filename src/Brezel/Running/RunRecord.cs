namespace Brezel.Running;

/// <summary>One line of the history: one attempt of a job.</summary>
/// <param name="Name">Name of the job.</param>
/// <param name="StartedAt">Start time in UTC.</param>
/// <param name="DurationMs">Duration in milliseconds.</param>
/// <param name="ExitCode">Exit code of the command, -1 after a timeout.</param>
/// <param name="Attempt">1 for the first try, 2 for the first retry. Lines before 0.7 don't have it.</param>
public record RunRecord(
    string Name,
    DateTimeOffset StartedAt,
    long DurationMs,
    int ExitCode,
    int Attempt = 1
)
{
    /// <summary>True if the exit code is 0.</summary>
    public bool Success => ExitCode == 0;
}
