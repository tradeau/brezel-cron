using Brezel.Config;

namespace Brezel.Notify;

/// <summary>Creates the notifier for the <c>[notify]</c> section.</summary>
public static class Notifiers
{
    /// <summary>Server used when there is no <c>ntfy_url</c>.</summary>
    public const string DefaultNtfyUrl = "https://ntfy.sh";

    /// <summary>Returns the configured notifier, or null if there is nothing to notify.</summary>
    /// <exception cref="FormatException">Unknown kind, or a key is missing for it.</exception>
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
