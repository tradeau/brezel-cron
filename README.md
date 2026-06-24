```
  ___              _
 | _ ) _ _ ___ ___| |
 | _ \| '_/ -_)_ /| |
 |___/|_| \___/__|___|

 brezel-cron
```

A small cron daemon written in C#/.NET. Runs jobs on a schedule, logs output, handles overlapping runs and timeouts.

## Features

- **TOML config** - jobs and settings in one file
- **Full cron syntax** - `* * * * *`, ranges, steps, lists, day names
- **Shortcuts** - `@daily HH:MM`, `@hourly`, `@weekly`, `@monthly`, `@every Xm`
- **Timezone** - per-daemon timezone via `settings.timezone`
- **Overlap guard** - skips a job that is still running from the previous tick
- **Timeout** - kills the process group on timeout (setsid on Linux)
- **Retries** - exponential backoff
- **Logs** - per-job per-run log files, rotation (keep last 5)

## Config

```toml
[settings]
timezone = "Europe/Paris"
log_dir  = "/var/log/brezel"

[[jobs]]
name     = "backup"
schedule = "@daily 03:00"
command  = "restic backup /home"
timeout  = "30m"
retries  = 2

[[jobs]]
name     = "cleanup"
schedule = "0 4 * * 1"
command  = "/opt/scripts/cleanup.sh"
```

## Usage

```
brezel [--config FILE] <command>

Commands:
  run      start the scheduler (default config: brezel.toml)
  list     list jobs and next run time
  check    validate config file
  logs     show job run logs
  trigger  trigger a job (via daemon or inline)
  version  show version
```

```sh
brezel run
brezel list
brezel check --config /etc/brezel/brezel.toml
brezel logs backup
brezel logs backup -f
brezel trigger backup
```

## Local API

Enable with `web_ui = true` in `[settings]`. Binds to `127.0.0.1:7788`.

```
GET  /api/jobs              list jobs with last status
GET  /api/runs?n=50         last N run records
POST /api/jobs/{name}/trigger  trigger a job immediately
```

`brezel trigger <name>` calls the API if a daemon is listening, otherwise runs the job inline.

## Build

Requires .NET 10 SDK.

```sh
make build      # build release binary
make test       # run tests
make release    # AOT publish for current platform
```

Or manually:

```sh
dotnet build
dotnet test tests/Brezel.Tests/
dotnet publish src/Brezel/ -c Release -r linux-x64
```

## Notes

- No web UI, no notifications, no systemd integration (use a service unit to run `brezel run`).
- AOT-compiled binary via `dotnet publish` with `PublishAot=true`.
- Cross-compiling arm64 from x86 Linux requires the target toolchain; easier to build on the target.
