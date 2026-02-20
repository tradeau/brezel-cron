using Brezel.Scheduling;

var jobs = new[]
{
    new { Name = "backup",  Expr = "0 2 * * *", Command = "echo backup done" },
    new { Name = "ping",    Expr = "* * * * *",  Command = "echo ping" },
};

var schedules = jobs.Select(j => (j.Name, Cron: CronExpression.Parse(j.Expr), j.Command)).ToArray();

Console.WriteLine("brezel prototype");
using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };

while (!cts.Token.IsCancellationRequested)
{
    var now = DateTime.Now;
    now = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0);
    foreach (var (name, cron, cmd) in schedules)
        if (cron.IsMatch(now))
            Console.WriteLine($"[{now:HH:mm}] run: {name}");
    Thread.Sleep(60_000);
}
