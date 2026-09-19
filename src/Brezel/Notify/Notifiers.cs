using Brezel.Config;

namespace Brezel.Notify;

public static class Notifiers
{
    public const string DefaultNtfyUrl = "https://ntfy.sh";

    public static INotifier? Create(NotifyConfig? cfg, HttpClient http)
    {
        if (cfg == null) return null;
        return cfg.OnFailure switch
        {
            "ntfy" => new NtfyNotifier(http, cfg.NtfyUrl ?? DefaultNtfyUrl,
                cfg.NtfyTopic ?? throw new FormatException("[notify]: ntfy needs 'ntfy_topic'")),
            "gotify" => new GotifyNotifier(http,
                cfg.GotifyUrl ?? throw new FormatException("[notify]: gotify needs 'gotify_url'"),
                cfg.GotifyToken ?? throw new FormatException("[notify]: gotify needs 'gotify_token'")),
            "webhook" => new WebhookNotifier(http,
                cfg.WebhookUrl ?? throw new FormatException("[notify]: webhook needs 'webhook_url'")),
            "none" => null,
            _ => throw new FormatException($"[notify]: unknown on_failure '{cfg.OnFailure}'"),
        };
    }
}
