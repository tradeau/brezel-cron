namespace Brezel.Running;

public record RunRecord(
    string Name,
    DateTimeOffset StartedAt,
    long DurationMs,
    int ExitCode
)
{
    public bool Success => ExitCode == 0;
}
