namespace Brezel.Web;

public record JobStatus(
    string Name,
    string Schedule,
    string NextRun,
    int? LastExitCode,
    long? LastDurationMs,
    string? LastStartedAt
);
