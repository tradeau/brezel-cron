namespace Brezel.Cli;

public static class CliArgs
{
    public static (string Command, string[] Remaining) Parse(string[] args)
    {
        if (args.Length == 0) return ("run", Array.Empty<string>());
        return (args[0], args[1..]);
    }
}
