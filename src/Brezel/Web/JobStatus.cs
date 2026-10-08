namespace Brezel.Web;

/// <summary>One row of <c>/api/jobs</c>. The <c>Last*</c> values are null if the job never ran.</summary>
/// <param name="Name">Name of the job.</param>
/// <param name="Schedule">Schedule as written in the config.</param>
/// <param name="NextRun">Next run in the configured timezone, ISO 8601 without offset.</param>
/// <param name="LastExitCode">Exit code of the last run.</param>
/// <param name="LastDurationMs">Duration of the last run in milliseconds.</param>
/// <param name="LastStartedAt">Start of the last run, ISO 8601 in UTC.</param>
public record JobStatus(
    string Name,
    string Schedule,
    string NextRun,
    int? LastExitCode,
    long? LastDurationMs,
    string? LastStartedAt
);
