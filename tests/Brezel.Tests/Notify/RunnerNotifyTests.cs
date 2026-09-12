using Brezel.Config;
using Brezel.Notify;
using Brezel.Running;
using Xunit;

namespace Brezel.Tests.Notify;

public class RunnerNotifyTests
{
    private sealed class RecordingNotifier : INotifier
    {
        public List<RunResult> Calls { get; } = new();
        public bool Throw { get; init; }

        public Task NotifyFailureAsync(JobDefinition job, RunResult result, CancellationToken ct)
        {
            Calls.Add(result);
            if (Throw) throw new HttpRequestException("server down");
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task Failure_NotifiesOnce()
    {
        var notifier = new RecordingNotifier();
        var job = new JobDefinition("fail", "* * * * *", "exit 4");
        var result = await JobRunner.RunJobAsync(job, notifier: notifier);
        Assert.False(result.Success);
        var call = Assert.Single(notifier.Calls);
        Assert.Equal(4, call.ExitCode);
    }

    [Fact]
    public async Task Success_DoesNotNotify()
    {
        var notifier = new RecordingNotifier();
        var job = new JobDefinition("ok", "* * * * *", "echo ok");
        await JobRunner.RunJobAsync(job, notifier: notifier);
        Assert.Empty(notifier.Calls);
    }

    [Fact]
    public async Task NotifierError_DoesNotBreakTheRun()
    {
        var notifier = new RecordingNotifier { Throw = true };
        var job = new JobDefinition("fail", "* * * * *", "exit 2");
        var result = await JobRunner.RunJobAsync(job, notifier: notifier);
        Assert.Equal(2, result.ExitCode);
        Assert.Single(notifier.Calls);
    }
}
