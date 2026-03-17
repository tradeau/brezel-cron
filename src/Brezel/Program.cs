using Brezel.Cli;
using Brezel.Running;
using Brezel.Scheduling;

// hardcoded pour tester - TODO: lire depuis config
var jobs = new[]
{
    new JobDefinition("backup",  "0 2 * * *",    "echo backup done"),
    new JobDefinition("cleanup", "*/10 * * * *", "echo cleanup"),
    new JobDefinition("ping",    "* * * * *",    "echo ping"),
};

var (cmd, _) = CliArgs.Parse(args);

switch (cmd)
{
    case "run":
        await RunLoop(jobs, CancellationToken.None);
        break;

    case "list":
        ListJobs(jobs);
        break;

    case "--help":
    case "help":
        CliArgs.PrintUsage();
        break;

    default:
        Console.Error.WriteLine($"unknown command: {cmd}");
        CliArgs.PrintUsage();
        Environment.Exit(1);
        break;
}

static void ListJobs(JobDefinition[] jobs)
{
    var now = DateTime.Now;
    Console.WriteLine($"{"NAME",-20} {"SCHEDULE",-20} NEXT RUN");
    Console.WriteLine(new string('-', 60));
    foreach (var job in jobs)
    {
        var sched = Schedule.Parse(job.Schedule);
        var next  = sched.GetNext(now);
        Console.WriteLine($"{job.Name,-20} {job.Schedule,-20} {next:yyyy-MM-dd HH:mm}");
    }
}

static async Task RunLoop(JobDefinition[] jobs, CancellationToken cancelToken)
{
    var schedules = jobs
        .Select(j => (Job: j, Sched: Schedule.Parse(j.Schedule)))
        .ToArray();

    Console.WriteLine($"brezel - {jobs.Length} jobs loaded");
    using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancelToken);
    Console.CancelKeyPress += (_, e) =>
    {
        e.Cancel = true;
        cts.Cancel();
        Console.WriteLine("stopping...");
    };

    while (!cts.Token.IsCancellationRequested)
    {
        var now = DateTime.Now;
        var nowTrunc = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0);

        var tasks = new List<Task>();
        foreach (var (job, sched) in schedules)
        {
            var prev = nowTrunc.AddMinutes(-1);
            if (sched.GetNext(prev) == nowTrunc)
                tasks.Add(JobRunner.RunJobAsync(job, cts.Token));
        }

        if (tasks.Count > 0)
        {
            try { await Task.WhenAll(tasks); }
            catch (OperationCanceledException) { break; }
        }

        var nextRun = schedules.Select(s => s.Sched.GetNext(nowTrunc)).Min();
        var delay = nextRun - DateTime.Now;
        if (delay > TimeSpan.Zero)
        {
            try { await Task.Delay(delay, cts.Token); }
            catch (OperationCanceledException) { break; }
        }
    }
}
