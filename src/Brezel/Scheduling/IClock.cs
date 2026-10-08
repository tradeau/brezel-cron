namespace Brezel.Scheduling;

/// <summary>Source of the current time. Exists so the tests can choose what time it is.</summary>
public interface IClock
{
    /// <summary>Now, in UTC.</summary>
    DateTimeOffset UtcNow { get; }
}

/// <summary>The real clock of the machine.</summary>
public sealed class SystemClock : IClock
{
    /// <summary>It has no state, one is enough.</summary>
    public static readonly SystemClock Instance = new();
    /// <inheritdoc/>
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
