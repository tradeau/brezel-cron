```
     ___       ___
   /     \   /     \
  |   (   \_/   )   |
   \   \       /   /
    \   \_____/   /
     \___/   \___/
      brezel-cron
```

# brezel-cron

**A tiny job scheduler for self-hosted boxes. One binary, one config file, no drama.**

I have written this because I was fighting with systemd timers on my Raspberry Pi since two years. I wanted cron, but with logs that I can actualy read, retries, and a way to see what has run this night without `grep`-ing through `journalctl`.

It's called *brezel* because the jobs loop back on themselves, like a pretzel. Also because I live in Germany now and it's the law.

---

## Features

- ⏱️ Standard cron syntax, plus friendly shortcuts (`@every 15m`, `@daily 03:30`)
- 🔁 Retries with backoff
- 🔒 No overlapping runs (a job won't start if its previous run is still going)
- 📜 Per-job log files with rotation
- 🌐 Optional tiny web UI on `localhost:7788` to see the last runs
- 🔔 Notifications on failure (ntfy, Gotify, plain webhook)
- 🪶 Single native binary (.NET Native AOT), ~12 MB, no runtime to install. Runs fine on my Pi 5

## Install

Build it yourself (needs the .NET 10 SDK, clang and zlib for the native binary, and node for the UI) :

```bash
git clone https://github.com/tradeau/brezel-cron.git
cd brezel-cron
make release
sudo install dist/brezel-linux-* /usr/local/bin/brezel
```

## Configuration

Create `~/.config/brezel/brezel.toml` :

```toml
[settings]
log_dir   = "~/.local/share/brezel/logs"
timezone  = "Europe/Berlin"
web_ui    = true

[notify]
on_failure = "ntfy"
ntfy_topic = "thomas-homelab"

[[job]]
name     = "backup-photos"
schedule = "@daily 03:30"
command  = "restic backup ~/Photos"
retries  = 3
timeout  = "2h"

[[job]]
name     = "check-disk"
schedule = "@every 30m"
command  = "/home/thomas/scripts/check-disk.sh"

[[job]]
name     = "renew-certs"
schedule = "0 4 * * 1"    # the monday at 4h
command  = "certbot renew --quiet"
```

Don't hesitate to open an issue if you have a problem with the configuration.

## Usage

```bash
brezel run              # start the scheduler (foreground)
brezel list             # list jobs and next run times
brezel trigger <name>   # run a job now
brezel logs <name>      # tail the latest log for a job
brezel check            # validate the config
```

Example:

```
$ brezel list
NAME            SCHEDULE        NEXT RUN              LAST STATUS
backup-photos   @daily 03:30    2026-10-17 03:30 CEST  ✅ ok (41m12s)
check-disk      @every 30m      2026-10-16 22:30 CEST  ✅ ok (0.2s)
renew-certs     0 4 * * 1       2026-10-19 04:00 CEST  ⚠️ retried 1x, ok
```

## Running as a service

```ini
# /etc/systemd/system/brezel.service
[Unit]
Description=brezel-cron scheduler
After=network-online.target

[Service]
User=thomas
ExecStart=/usr/local/bin/brezel run
Restart=on-failure

[Install]
WantedBy=multi-user.target
```

Yes, I see the irony of using systemd to run the thing that replaces systemd timers.

## Non-goals

- Distributed scheduling. Use something like Nomad or Temporal if you need that.
- A big web dashboard. The UI is meant to be small and stay small.
- Windows service mode. It's .NET so it compiles on Windows and `brezel run` works, but I don't test it. Voilà.

## Building

```bash
make build          # current platform
make release        # linux-x64, linux-arm64 (Native AOT, build on the target arch)
make test           # dotnet test + the few UI tests
```

## License

Apache-2.0 © Thomas Radeau
