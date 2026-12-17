using Brezel;
using Brezel.Cli;
using Brezel.Config;
using Brezel.Logs;
using Brezel.Notify;
using Brezel.Running;
using Brezel.Scheduling;
using Brezel.Web;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;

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
        if (resp.StatusCode == System.Net.HttpStatusCode.Conflict)
        {
            Console.Error.WriteLine($"'{jobName}' is still running");
            Environment.Exit(1);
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
    var nameWidth  = Math.Max(15, cfg.Jobs.Select(j => j.Name.Length).DefaultIfEmpty().Max());
    var schedWidth = Math.Max(15, cfg.Jobs.Select(j => j.Schedule.Length).DefaultIfEmpty().Max());
    Console.WriteLine($"{"NAME".PadRight(nameWidth)} {"SCHEDULE".PadRight(schedWidth)} {"NEXT RUN",-22} LAST STATUS");
    foreach (var job in cfg.Jobs)
    {
        var sched = Schedule.Parse(job.Schedule);
        string when = "-"; // @reboot has no next time
        if (sched is not RebootSchedule)
        {
            var next = sched.GetNext(now);
            when = $"{next:yyyy-MM-dd HH:mm} {ListFormat.Zone(tz, next)}";
        }
        Console.WriteLine($"{job.Name.PadRight(nameWidth)} {job.Schedule.PadRight(schedWidth)} {when,-22} {ListFormat.Status(history.ReadLast(job.Name))}");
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
    // default is 100s, too long when ntfy.sh don't answer and the guard waits for us
    using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
    var live = LoadedConfig.From(cfg, http);
    if (live.Notifier != null)
        Console.WriteLine($"notify on failure: {cfg.Notify!.OnFailure}");

    using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancelToken);
    var running = new List<Task>();

    // the only place that starts a job, for the loop, @reboot and the api. false = still running
    bool StartJob(JobDefinition job, bool manual)
    {
        if (!guard.TryEnter(job.Name)) return false;
        // no notify for manual runs, you see the result anyway
        var task = JobRunner.RunJobAsync(job, cts.Token, logDir, history, manual ? null : live.Notifier)
            .ContinueWith(_ => guard.Exit(job.Name));
        lock (running)
        {
            running.RemoveAll(t => t.IsCompleted);
            running.Add(task);
        }
        return true;
    }

    ApiServer? api = null;
    if (cfg.Settings.WebUi == true)
    {
        api = new ApiServer(cfg, history, job => StartJob(job, manual: true));
        await api.StartAsync(CancellationToken.None);
        Console.WriteLine("brezel api: http://127.0.0.1:7788");
    }

    Console.WriteLine($"brezel - {cfg.Jobs.Length} jobs loaded from {configPath}");
    Console.CancelKeyPress += (_, e) =>
    {
        e.Cancel = true;
        cts.Cancel();
        // Feierabend
        Console.WriteLine("stopping...");
    };
    // systemctl stop sends SIGTERM and not ctrl+c. without this the jobs stay as orphans, and with
    // web_ui the asp.net host catches the signal and the process never exits
    using var sigterm = PosixSignalRegistration.Create(PosixSignal.SIGTERM, ctx =>
    {
        ctx.Cancel = true;
        cts.Cancel();
        Console.WriteLine("stopping...");
    });

    // SIGHUP = reload the config. only jobs and [notify], timezone / log_dir / web_ui need a restart.
    var reload = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    using var sighup = OperatingSystem.IsWindows()
        ? null
        : PosixSignalRegistration.Create(PosixSignal.SIGHUP, ctx =>
        {
            ctx.Cancel = true; // default action for SIGHUP is to exit
            reload.TrySetResult();
        });

    // fire @reboot jobs immediately at startup
    foreach (var (job, sched) in live.Schedules)
    {
        if (sched is RebootSchedule rb)
        {
            rb.GetNext(DateTime.Now); // consume the fire token
            StartJob(job, manual: false);
        }
    }

    var lastTick = DateTime.MinValue;
    while (!cts.Token.IsCancellationRequested)
    {
        if (reload.Task.IsCompleted)
        {
            reload = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // running jobs keep their old JobDefinition, the guard is per name so no double run
            var next = LoadedConfig.TryLoad(configPath, http, out var error);
            if (next == null)
            {
                Console.WriteLine($"reload failed, keep the old config: {error}");
            }
            else
            {
                live = next;
                api?.UpdateConfig(live.Config);
                Console.WriteLine($"reloaded {configPath}: {live.Config.Jobs.Length} jobs");
            }
        }

        var now = scheduler.LocalNow();
        var nowTrunc = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0);

        // TODO: when the clocks go back, 02:00-02:59 comes two times. the second time is not > lastTick,
        // so nothing starts for one hour. good for "@daily 02:30", bad for "@every 15m": on 2026-10-25
        // check-disk made a pause. needs the UTC offset here and not only the local time.
        // skipped test: SchedulerTests.LocalNow_RepeatedHour_IsNotTheSameTime

        // lastTick: a reload (or an early wake up) in the same minute must not start the jobs again
        if (nowTrunc > lastTick && !scheduler.IsInvalidTime(nowTrunc))
        {
            lastTick = nowTrunc;
            foreach (var (job, sched) in live.Schedules)
            {
                if (sched is RebootSchedule) continue; // only at real startup, not on reload
                var prev = nowTrunc.AddMinutes(-1);
                if (sched.GetNext(prev) != nowTrunc) continue;
                // not awaited, a 2h backup must not block the other jobs
                if (!StartJob(job, manual: false))
                    Console.WriteLine($"[{nowTrunc:HH:mm}] skip {job.Name}: still running");
            }
        }

        var nextRun = live.Schedules
            .Select(s => s.Sched.GetNext(nowTrunc))
            .DefaultIfEmpty(DateTime.MaxValue)
            .Min();
        var delay = nextRun - scheduler.LocalNow();
        // wake up at least every minute: no jobs / only @reboot, suspend, clock jumps
        if (delay > TimeSpan.FromMinutes(1)) delay = TimeSpan.FromMinutes(1);
        if (delay > TimeSpan.Zero)
            await Task.WhenAny(Task.Delay(delay, cts.Token), reload.Task);
    }

    // api first, so nobody can start a new job while we wait
    if (api != null) await api.StopAsync(CancellationToken.None);
    Task[] left;
    lock (running) left = running.Where(t => !t.IsCompleted).ToArray();
    if (left.Length > 0)
    {
        Console.WriteLine($"waiting for {left.Length} running job(s)...");
        await Task.WhenAll(left);
    }
}
