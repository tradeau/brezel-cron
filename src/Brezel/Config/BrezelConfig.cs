namespace Brezel.Config;

public record BrezelConfig(Settings Settings, JobDefinition[] Jobs, NotifyConfig? Notify = null);

public record Settings(string? Timezone, string? LogDir, bool? WebUi = null);

public record NotifyConfig(string OnFailure, string? NtfyUrl = null, string? NtfyTopic = null,
    string? GotifyUrl = null, string? GotifyToken = null, string? WebhookUrl = null);

public record JobDefinition(string Name, string Schedule, string Command, TimeSpan? Timeout = null, int Retries = 0);
