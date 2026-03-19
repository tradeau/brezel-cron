using Brezel.Config;
using Brezel.Running;
using Xunit;

namespace Brezel.Tests.Running;

public class JobRunnerTests
{
    private static string EchoCmd(string msg) =>
        OperatingSystem.IsWindows() ? $"cmd.exe /c echo {msg}" : $"echo {msg}";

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
}
