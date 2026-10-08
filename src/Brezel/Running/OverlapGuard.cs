using System.Collections.Concurrent;

namespace Brezel.Running;

/// <summary>Remembers which jobs are running, so the same job never runs twice at the same time.</summary>
public sealed class OverlapGuard
{
    // merde, the lock isn't released if the job crashes. the run loop calls Exit in a ContinueWith, it runs in every case
    private readonly ConcurrentDictionary<string, byte> _running = new();

    /// <summary>Marks the job as running. Returns false if it already is.</summary>
    public bool TryEnter(string jobName) => _running.TryAdd(jobName, 0);

    /// <summary>Marks the job as finished. Call it only when the process has really exited.</summary>
    public void Exit(string jobName) => _running.TryRemove(jobName, out _);

    /// <summary>Returns true while the job is running.</summary>
    public bool IsRunning(string jobName) => _running.ContainsKey(jobName);
}
