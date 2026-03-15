using Tomlyn;

namespace Brezel.Config;

public static class ConfigLoader
{
    // TODO: finir le parsing - pour l'instant seulement [settings]
    public static BrezelConfig Load(string path)
    {
        var toml = File.ReadAllText(path);
        var table = Toml.Parse(toml);

        // TODO: parser les jobs
        var settings = new Settings(null);
        return new BrezelConfig(settings, Array.Empty<JobDefinition>());
    }
}
