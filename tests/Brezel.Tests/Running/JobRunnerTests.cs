using Brezel.Config;
using Brezel.Running;
using Xunit;

namespace Brezel.Tests.Running;

public class JobRunnerTests
{
    private static string EchoCmd(string msg) =>
        OperatingSystem.IsWindows() ? $"cmd.exe /c echo {msg}" : $"echo {msg}";

    private static string SleepCmd(int seconds) =>
        OperatingSystem.IsWindows() ? $"ping -n {seconds + 1} 127.0.0.1" : $"sleep {seconds}";

    private static JobDefinition MakeJob(string name, string cmd) =>
        new(name, "* * * * *", cmd);

    [Fact]
    public async Task RunJob_ExitZero_IsSuccess()
    {
        var job = OperatingSystem.IsWindows()
            ? MakeJob("ok", "exit 0")
            : MakeJob("ok", "exit 0");

        var result = await JobRunner.RunJobAsync(job);
        Assert.True(result.Success);
        Assert.Equal(0, result.ExitCode);
    }

    [Fact]
    public async Task RunJob_NonZeroExit_IsFailure()
    {
        var job = OperatingSystem.IsWindows()
            ? MakeJob("fail", "exit 3")
            : MakeJob("fail", "exit 3");

        var result = await JobRunner.RunJobAsync(job);
        Assert.False(result.Success);
        Assert.Equal(3, result.ExitCode);
    }

    [Fact]
    public async Task RunJob_CapturesOutput()
    {
        var job = MakeJob("out", OperatingSystem.IsWindows() ? "echo hello" : "echo hello");
        var result = await JobRunner.RunJobAsync(job);
        Assert.True(result.Success);
        Assert.Contains("hello", result.Output);
    }

    [Fact]
    public async Task RunJob_KeepsArguments()
    {
        var result = await JobRunner.RunJobAsync(MakeJob("args", "echo one two&& exit 5"));
        Assert.Equal("one two", result.Output.Trim());
        Assert.Equal(5, result.ExitCode);
    }

    [Fact]
    public async Task RunJob_Timeout_KillsJob()
    {
        // sleep long enough to get killed
        var job = new JobDefinition("slow", "* * * * *", SleepCmd(30), Timeout: TimeSpan.FromMilliseconds(500));
        var result = await JobRunner.RunJobAsync(job);
        Assert.Equal(-1, result.ExitCode);
    }

    [Fact]
    public async Task RunJob_NoTimeout_RunsNormally()
    {
        var job = new JobDefinition("ok", "* * * * *", "echo hi");
        var result = await JobRunner.RunJobAsync(job);
        Assert.True(result.Success);
    }

    [Fact]
    public async Task RunJob_Retries_Zero_NoRetry()
    {
        var job = new JobDefinition("fail", "* * * * *", "exit 1", Retries: 0);
        var result = await JobRunner.RunJobAsync(job);
        Assert.False(result.Success);
        Assert.Equal(1, result.ExitCode);
    }

    [Fact]
    public async Task RunJob_Success_NoRetryNeeded()
    {
        var job = new JobDefinition("ok", "* * * * *", "echo ok", Retries: 3);
        var result = await JobRunner.RunJobAsync(job);
        Assert.True(result.Success);
    }

    [Fact]
    public async Task RunJob_Timeout_KillsChildProcess()
    {
        // the sleep is a child of the shell, both should be killed
        var job = new JobDefinition("slow2", "* * * * *", SleepCmd(30), Timeout: TimeSpan.FromMilliseconds(500));
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var result = await JobRunner.RunJobAsync(job);
        sw.Stop();
        Assert.Equal(-1, result.ExitCode);
        // should have been killed well before the full sleep duration
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(5));
    }
}
