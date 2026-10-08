using Brezel.Config;
using Brezel.Running;

namespace Brezel.Notify;

/// <summary>Sends a message somewhere when a job has failed.</summary>
public interface INotifier
{
    /// <summary>Called once per failed job, after the last retry.</summary>
    /// <exception cref="HttpRequestException">The server can't be reached or answered with an error.</exception>
    Task NotifyFailureAsync(JobDefinition job, RunResult result, CancellationToken ct);
}
