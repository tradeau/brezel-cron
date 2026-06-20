namespace Brezel.Config;

public record BrezelConfig(Settings Settings, JobDefinition[] Jobs);

public record Settings(string? Timezone, string? LogDir, bool? WebUi = null);

public record JobDefinition(string Name, string Schedule, string Command, TimeSpan? Timeout = null, int Retries = 0);
