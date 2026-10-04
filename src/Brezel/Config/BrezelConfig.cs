namespace Brezel.Config;

/// <summary>The whole config file.</summary>
/// <param name="Settings">The <c>[settings]</c> section, with defaults if it is missing.</param>
/// <param name="Jobs">The jobs, in the order of the file.</param>
/// <param name="Notify">The <c>[notify]</c> section, or null if there is none.</param>
public record BrezelConfig(Settings Settings, JobDefinition[] Jobs, NotifyConfig? Notify = null);

/// <summary>The <c>[settings]</c> section. Changes need a restart, SIGHUP does not apply them.</summary>
/// <param name="Timezone">IANA id like <c>Europe/Berlin</c>. Null is the timezone of the system.</param>
/// <param name="LogDir">Folder for the job logs. Null is <c>~/.local/state/brezel/logs</c>.</param>
/// <param name="WebUi">Starts the web UI and the local API on port 7788.</param>
public record Settings(string? Timezone, string? LogDir, bool? WebUi = null);

/// <summary>The <c>[notify]</c> section. Only the keys of the chosen kind are needed.</summary>
/// <param name="OnFailure"><c>ntfy</c>, <c>gotify</c>, <c>webhook</c> or <c>none</c>.</param>
/// <param name="NtfyUrl">Own ntfy server. Null is ntfy.sh.</param>
/// <param name="NtfyTopic">Topic to publish on.</param>
/// <param name="GotifyUrl">Base url of the Gotify server.</param>
/// <param name="GotifyToken">Application token of Gotify.</param>
/// <param name="WebhookUrl">Url that gets the JSON payload.</param>
public record NotifyConfig(string OnFailure, string? NtfyUrl = null, string? NtfyTopic = null,
    string? GotifyUrl = null, string? GotifyToken = null, string? WebhookUrl = null);

/// <summary>One job of the config file.</summary>
/// <param name="Name">Unique name, also used as folder name for the logs.</param>
/// <param name="Schedule">Cron expression or shortcut, see <see cref="Brezel.Scheduling.Schedule.Parse"/>.</param>
/// <param name="Command">Command line, executed by the shell.</param>
/// <param name="Timeout">The job is killed after this time. Null is no limit.</param>
/// <param name="Retries">How many times to try again after a failure.</param>
public record JobDefinition(string Name, string Schedule, string Command, TimeSpan? Timeout = null, int Retries = 0);
