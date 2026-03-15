namespace Brezel.Config;

// TODO: compléter
public record BrezelConfig(
    Settings Settings,
    JobDefinition[] Jobs
);

public record Settings(
    string? Timezone  // e.g. "Europe/Berlin"
);

public record JobDefinition(
    string Name,
    string Schedule,
    string Command
);
