using Brezel;
using Brezel.Cli;
using Brezel.Config;
using Brezel.Logs;
using Brezel.Notify;
using Brezel.Running;
using Brezel.Scheduling;
using Brezel.Web;
using System.Collections.Concurrent;

var (cmd, rest) = CliArgs.Parse(args);

// --config path
string configPath = ConfigLoader.DefaultPath;
var restList = rest.ToList();
int cfgIdx = restList.IndexOf("--config");
if (cfgIdx >= 0 && cfgIdx + 1 < restList.Count)
{
    configPath = restList[cfgIdx + 1];
    restList.RemoveRange(cfgIdx, 2);
}

switch (cmd)
{
    case "run":
        await RunLoop(configPath, CancellationToken.None);
        break;

    case "list":
        await ListJobs(configPath);
        break;

    case "version":
    case "--version":
        Console.WriteLine($"brezel {BrezelInfo.Version}");
        break;

    case "check":
        CheckConfig(configPath);
        break;

    case "logs":
    {
        var jobName = restList.Count > 0 ? restList[0] : null;
        bool follow = restList.Contains("-f");
        ShowLogs(configPath, jobName, follow);
        break;
    }

    case "trigger":
    {
        var jobName = restList.Count > 0 ? restList[0] : null;
        await TriggerJob(configPath, jobName);
        break;
    }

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

static async Task TriggerJob(string configPath, string? jobName)
{
    if (jobName == null)
    {
        Console.Error.WriteLine("usage: brezel trigger <name>");
        Environment.Exit(1);
    }

    // try the running daemon first
    try
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
        var resp = await http.PostAsync($"http://127.0.0.1:7788/api/jobs/{Uri.EscapeDataString(jobName)}/trigger",
            null);
        if (resp.IsSuccessStatusCode)
        {
            Console.WriteLine($"triggered '{jobName}' via daemon");
            return;
        }
    }
    catch
    {
        // no daemon, run inline
    }

    var cfg = LoadConfig(configPath);
    var job = cfg.Jobs.FirstOrDefault(j => j.Name == jobName);
    if (job == null)
    {
        Console.Error.WriteLine($"job '{jobName}' not found in config");
        Environment.Exit(1);
    }
    // no notify for manual runs, you see the result anyway
    Console.WriteLine($"no daemon running, running '{jobName}' inline");
    var history = new JobHistory(JobHistory.DefaultStateDir());
    var result  = await JobRunner.RunJobAsync(job, CancellationToken.None,
        cfg.Settings.LogDir ?? Brezel.Logs.JobLogger.DefaultLogDir(), history);
    Console.Write(result.Output);
    if (!result.Success)
        Environment.Exit(result.ExitCode);
}

static void ShowLogs(string configPath, string? jobName, bool follow)
{
    var cfg = LoadConfig(configPath);
    var logDir = cfg.Settings.LogDir ?? JobLogger.DefaultLogDir();

    if (jobName == null)
    {
        Console.Error.WriteLine("usage: brezel logs <name> [-f]");
        Environment.Exit(1);
    }

    var dir = Path.Combine(logDir, jobName);
    if (!Directory.Exists(dir))
    {
        Console.Error.WriteLine($"no logs for '{jobName}'");
        return;
    }

    var files = Directory.GetFiles(dir, "run-*.log")
        .OrderByDescending(f => f)
        .ToArray();
    if (files.Length == 0)
    {
        Console.Error.WriteLine($"no logs for '{jobName}'");
        return;
    }

    if (!follow)
    {
        // show list of runs, then print latest
        Console.WriteLine($"logs for '{jobName}' ({files.Length} run(s)):");
        for (int i = 0; i < Math.Min(files.Length, 5); i++)
        {
            var fi = new FileInfo(files[i]);
            Console.WriteLine($"  {fi.Name}  ({fi.Length} bytes)");
        }
        Console.WriteLine();
        Console.Write(File.ReadAllText(files[0]));
        return;
    }

    // -f: tail and follow the latest log file
    using var fs = new FileStream(files[0], FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
    using var sr = new StreamReader(fs);
    Console.Write(sr.ReadToEnd());
    Console.CancelKeyPress += (_, e) => e.Cancel = true;
    while (!Console.KeyAvailable)
    {
        var line = sr.ReadLine();
        if (line != null) Console.WriteLine(line);
        else Thread.Sleep(500);
    }
}

static void CheckConfig(string path)
{
    try
    {
        var cfg = ConfigLoader.Load(path);
        Console.WriteLine($"ok: {cfg.Jobs.Length} job(s) in {path}");
        foreach (var job in cfg.Jobs)
        {
            Schedule.Parse(job.Schedule); // throws if invalid
            Console.WriteLine($"  {job.Name}: schedule ok");
        }
        if (cfg.Notify != null)
        {
            using var http = new HttpClient();
            Notifiers.Create(cfg.Notify, http); // throws if a needed key is missing
            Console.WriteLine($"  notify: {cfg.Notify.OnFailure} ok");
        }
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"config error: {ex.Message}");
        Environment.Exit(1);
    }
}

static BrezelConfig LoadConfig(string path)
{
    if (!File.Exists(path))
    {
        Console.Error.WriteLine($"config not found: {path}");
        Environment.Exit(1);
    }
    return ConfigLoader.Load(path);
}

static Task ListJobs(string configPath)
{
    var cfg = LoadConfig(configPath);
    var tz = Scheduler.ResolveTimeZone(cfg.Settings.Timezone);
    var now = new Scheduler(tz: tz).LocalNow();
    var history = new JobHistory(JobHistory.DefaultStateDir());
    Console.WriteLine($"{"NAME",-20} {"SCHEDULE",-20} {"NEXT RUN",-17} {"LAST",-10} DUR");
    Console.WriteLine(new string('-', 76));
    foreach (var job in cfg.Jobs)
    {
        var sched = Schedule.Parse(job.Schedule);
        var next  = sched.GetNext(now);
        var last  = history.ReadLast(job.Name);
        var status = last == null ? "-" : (last.Success ? "ok" : $"exit {last.ExitCode}");
        var dur    = last == null ? "-" : TimeSpan.FromMilliseconds(last.DurationMs).ToString(@"m\:ss");
        Console.WriteLine($"{job.Name,-20} {job.Schedule,-20} {next:yyyy-MM-dd HH:mm}  {status,-10} {dur}");
    }
    return Task.CompletedTask;
}

static async Task RunLoop(string configPath, CancellationToken cancelToken)
{
    var cfg = LoadConfig(configPath);
    var tz = Scheduler.ResolveTimeZone(cfg.Settings.Timezone);
    var scheduler = new Scheduler(tz: tz);
    var guard = new OverlapGuard();
    var logDir   = cfg.Settings.LogDir ?? Brezel.Logs.JobLogger.DefaultLogDir();
    var stateDir = JobHistory.DefaultStateDir();
    var history  = new JobHistory(stateDir);
    var schedules = cfg.Jobs
        .Select(j => (Job: j, Sched: Schedule.Parse(j.Schedule)))
        .ToArray();
    // default is 100s, too long when ntfy.sh don't answer and the guard waits for us
    using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
    var notifier = Notifiers.Create(cfg.Notify, http);
    if (notifier != null)
        Console.WriteLine($"notify on failure: {cfg.Notify!.OnFailure}");

    ApiServer? api = null;
    if (cfg.Settings.WebUi == true)
    {
        api = new ApiServer(cfg, history);
        await api.StartAsync(CancellationToken.None);
        Console.WriteLine("brezel api: http://127.0.0.1:7788");
    }

    Console.WriteLine($"brezel - {cfg.Jobs.Length} jobs loaded from {configPath}");
    using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancelToken);
    Console.CancelKeyPress += (_, e) =>
    {
        e.Cancel = true;
        cts.Cancel();
        // Feierabend
        Console.WriteLine("stopping...");
    };

    // fire @reboot jobs immediately at startup
    foreach (var (job, sched) in schedules)
    {
        if (sched is RebootSchedule rb)
        {
            rb.GetNext(DateTime.Now); // consume the fire token
            if (guard.TryEnter(job.Name))
                _ = JobRunner.RunJobAsync(job, cts.Token, logDir, history, notifier)
                    .ContinueWith(_ => guard.Exit(job.Name));
        }
    }

    while (!cts.Token.IsCancellationRequested)
    {
        var now = scheduler.LocalNow();
        var nowTrunc = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0);

        var tasks = new List<Task>();
        if (!scheduler.IsInvalidTime(nowTrunc))
        {
            foreach (var (job, sched) in schedules)
            {
                if (sched is RebootSchedule) continue; // already ran at startup
                var prev = nowTrunc.AddMinutes(-1);
                if (sched.GetNext(prev) != nowTrunc) continue;
                if (!guard.TryEnter(job.Name))
                {
                    Console.WriteLine($"[{nowTrunc:HH:mm}] skip {job.Name}: still running");
                    continue;
                }
                tasks.Add(JobRunner.RunJobAsync(job, cts.Token, logDir, history, notifier)
                    .ContinueWith(_ => guard.Exit(job.Name)));
            }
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
    if (api != null) await api.StopAsync(CancellationToken.None);
}
