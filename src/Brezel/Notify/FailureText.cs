using Brezel.Config;
using Brezel.Running;

namespace Brezel.Notify;

internal static class FailureText
{
    public static string Title(JobDefinition job) => $"brezel: {job.Name} failed";

    public static string Status(RunResult result) =>
        result.ExitCode == -1 ? "timeout" : $"exit {result.ExitCode}";

    public static string Body(RunResult result, int maxLines = 10)
    {
        var tail = OutputTail(result, maxLines);
        return tail.Length == 0 ? Status(result) : $"{Status(result)}\n\n{tail}";
    }

    public static string OutputTail(RunResult result, int maxLines = 10)
    {
        var lines = result.Output
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.TrimEnd('\r'))
            .TakeLast(maxLines);
        return string.Join('\n', lines);
    }
}
