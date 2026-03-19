using Tomlyn;
using Tomlyn.Model;

namespace Brezel.Config;

public static class ConfigLoader
{
    public static readonly string DefaultPath =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".config", "brezel", "brezel.toml");

    // TODO: finir le parsing des jobs
    public static BrezelConfig Load(string path)
    {
        var toml = File.ReadAllText(path);
        var table = Toml.ToModel(toml);

        var settings = new Settings(null, null);
        if (table.TryGetValue("settings", out var rawSettings) && rawSettings is TomlTable st)
        {
            settings = new Settings(
                st.TryGetValue("timezone", out var tz) ? tz as string : null,
                st.TryGetValue("log_dir",  out var ld) ? ld as string : null
            );
        }

        // TODO: parser [[jobs]]
        return new BrezelConfig(settings, Array.Empty<JobDefinition>());
    }
}
