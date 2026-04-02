using System.Collections.Concurrent;

namespace Brezel.Running;

public sealed class OverlapGuard
{
    // merde, the lock isn't released if the job crashes - Task ensures cleanup via finally
    private readonly ConcurrentDictionary<string, byte> _running = new();

    public bool TryEnter(string jobName) => _running.TryAdd(jobName, 0);

    public void Exit(string jobName) => _running.TryRemove(jobName, out _);

    public bool IsRunning(string jobName) => _running.ContainsKey(jobName);
}
