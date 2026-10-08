namespace Brezel.Cli;

/// <summary>Minimal command line parsing: first argument is the command, the rest belongs to it.</summary>
public static class CliArgs
{
    /// <summary>Splits the arguments. No argument at all means <c>run</c>.</summary>
    public static (string Command, string[] Remaining) Parse(string[] args)
    {
        if (args.Length == 0) return ("run", Array.Empty<string>());
        return (args[0], args[1..]);
    }

    /// <summary>Prints the help to stderr.</summary>
    public static void PrintUsage()
    {
        Console.Error.WriteLine("usage: brezel <command> [--config path] [options]");
        Console.Error.WriteLine();
        Console.Error.WriteLine("commands:");
        Console.Error.WriteLine("  run      start the scheduler");
        Console.Error.WriteLine("  list     show jobs and next run times");
        Console.Error.WriteLine("  check    validate config file");
        Console.Error.WriteLine("  logs     show job run logs");
        Console.Error.WriteLine("  trigger  trigger a job (via daemon or inline)");
        Console.Error.WriteLine("  version  show version");
    }
}
