using Brezel.Running;
using Brezel.Scheduling;

// hardcoded pour tester - TODO: lire depuis config
var jobs = new[]
{
    new JobDefinition("backup",  "0 2 * * *",    "echo backup done"),
    new JobDefinition("cleanup", "*/10 * * * *", "echo cleanup"),
    new JobDefinition("ping",    "* * * * *",    "echo ping"),
};

var schedules = jobs
    .Select(j => (Job: j, Sched: Schedule.Parse(j.Schedule)))
    .ToArray();

Console.WriteLine($"brezel - {jobs.Length} jobs loaded");
using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };

while (!cts.Token.IsCancellationRequested)
{
    var now = DateTime.Now;
    now = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0);

    foreach (var (job, sched) in schedules)
    {
        var prev = now.AddMinutes(-1);
        if (sched.GetNext(prev) == now)
        {
            var result = JobRunner.RunJob(job);
            if (!result.Success)
                Console.Error.WriteLine($"  job {job.Name} failed with exit {result.ExitCode}");
        }
    }

    var next = now.AddMinutes(1);
    var delay = next - DateTime.Now;
    if (delay > TimeSpan.Zero)
        Thread.Sleep(delay);
}
