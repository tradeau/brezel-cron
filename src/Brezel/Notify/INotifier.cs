using Brezel.Config;
using Brezel.Running;

namespace Brezel.Notify;

public interface INotifier
{
    Task NotifyFailureAsync(JobDefinition job, RunResult result, CancellationToken ct);
}
