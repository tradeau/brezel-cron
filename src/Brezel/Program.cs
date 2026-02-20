// prototype - tout dans Program.cs pour l'instant
// TODO: séparer le parser, lire config depuis fichier

var jobs = new[]
{
    new { Name = "backup",  Cron = "0 2 * * *", Command = "echo backup done" },
    new { Name = "ping",    Cron = "* * * * *",  Command = "echo ping" },
};

static bool MatchField(string f, int v)
{
    if (f == "*") return true;
    return int.TryParse(f, out var n) && n == v;
}

static bool IsDue(string cron, DateTime now)
{
    var p = cron.Split(' ');
    return p.Length == 5
        && MatchField(p[0], now.Minute)
        && MatchField(p[1], now.Hour)
        && MatchField(p[2], now.Day)
        && MatchField(p[3], now.Month)
        && MatchField(p[4], (int)now.DayOfWeek);
}

Console.WriteLine("brezel prototype");
using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };

while (!cts.Token.IsCancellationRequested)
{
    var now = DateTime.Now;
    now = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0);
    foreach (var job in jobs)
        if (IsDue(job.Cron, now))
            Console.WriteLine($"[{now:HH:mm}] run: {job.Name}");
    Thread.Sleep(60_000);
}
