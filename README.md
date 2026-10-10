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
- **Retries** - exponential backoff with a bit of jitter
- **Logs** - per-job per-run log files, rotation (keep last 5)
- **Notifications** - ntfy, Gotify or a plain webhook when a job fails
- **Reload** - `kill -HUP` reloads the jobs without stopping the running ones

## Config

```toml
[settings]
timezone = "Europe/Paris"
log_dir  = "/var/log/brezel"

[notify]
on_failure = "ntfy"
ntfy_topic = "my-homelab"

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

## Notifications

When a job fails (after the last retry), brezel sends one message. Pick one in `[notify]`:

| on_failure | keys |
|---|---|
| `ntfy` | `ntfy_topic`, `ntfy_url` (default `https://ntfy.sh`) |
| `gotify` | `gotify_url`, `gotify_token` |
| `webhook` | `webhook_url` |

The webhook gets a POST with a JSON like this:

```json
{"job":"backup","status":"exit 3","exit_code":3,"host":"kringel","at":"2026-09-19T03:00:41+02:00","output_tail":"..."}
```

Manual runs (`brezel trigger`, the run now button) don't notify, you see the result anyway.

## Reload

```sh
kill -HUP $(pidof brezel)
```

Reloads the jobs and `[notify]`. Running jobs continue with their old definition. If the new
file is broken, brezel says it in the output and keeps the old config. `timezone`, `log_dir` and
`web_ui` need a restart.

## Running as a service

There is a unit in [contrib/brezel.service](contrib/brezel.service). Change `User=`, then:

```sh
sudo cp contrib/brezel.service /etc/systemd/system/
sudo systemctl daemon-reload
sudo systemctl enable --now brezel
```

`systemctl reload brezel` reloads the config, `systemctl stop brezel` also stops the running jobs.

Yes, I see the irony of using systemd to run the thing that replaces systemd timers.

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

- SIGHUP reload is Linux only. On Windows it's ignored.
- AOT-compiled binary via `dotnet publish` with `PublishAot=true`.
- Cross-compiling arm64 from x86 Linux requires the target toolchain; easier to build on the target.
