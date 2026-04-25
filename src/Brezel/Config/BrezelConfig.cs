namespace Brezel.Config;

public record BrezelConfig(Settings Settings, JobDefinition[] Jobs);

public record Settings(string? Timezone, string? LogDir);

public record JobDefinition(string Name, string Schedule, string Command, TimeSpan? Timeout = null, int Retries = 0);
