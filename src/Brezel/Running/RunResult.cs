namespace Brezel.Running;

public record RunResult(string JobName, int ExitCode, string Output)
{
    public bool Success => ExitCode == 0;
}
