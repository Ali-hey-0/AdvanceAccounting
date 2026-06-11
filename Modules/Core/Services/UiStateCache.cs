using System.Collections.Concurrent;

namespace AdvancedAccounting.Modules.Core.Services;

public sealed class UiStateCache
{
    private readonly ConcurrentDictionary<string, CacheEntry> _entries =
        new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _gates =
        new(StringComparer.Ordinal);

    public async Task<T> GetOrCreateAsync<T>(
        string key,
        Func<Task<T>> factory,
        TimeSpan lifetime,
        bool forceRefresh = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(factory);

        if (lifetime <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(lifetime),
                "Cache lifetime must be greater than zero.");
        }

        if (!forceRefresh && TryGet(key, out T? cachedValue))
        {
            return cachedValue!;
        }

        var gate = _gates.GetOrAdd(
            key,
            static _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync();

        try
        {
            if (!forceRefresh && TryGet(key, out cachedValue))
            {
                return cachedValue!;
            }

            var value = await factory();
            _entries[key] = new CacheEntry(
                value!,
                typeof(T),
                DateTimeOffset.UtcNow.Add(lifetime));

            return value;
        }
        finally
        {
            gate.Release();
        }
    }

    public bool TryGet<T>(string key, out T? value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        if (_entries.TryGetValue(key, out var entry))
        {
            if (entry.ExpiresAt > DateTimeOffset.UtcNow &&
                entry.ValueType == typeof(T) &&
                entry.Value is T typedValue)
            {
                value = typedValue;
                return true;
            }

            _entries.TryRemove(key, out _);
            _gates.TryRemove(key, out _);
        }

        value = default;
        return false;
    }

    public void Invalidate(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        _entries.TryRemove(key, out _);
        _gates.TryRemove(key, out _);
    }

    public void InvalidateByPrefix(string prefix)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(prefix);

        foreach (var key in _entries.Keys)
        {
            if (key.StartsWith(prefix, StringComparison.Ordinal))
            {
                _entries.TryRemove(key, out _);
                _gates.TryRemove(key, out _);
            }
        }

        foreach (var key in _gates.Keys)
        {
            if (key.StartsWith(prefix, StringComparison.Ordinal))
            {
                _gates.TryRemove(key, out _);
            }
        }
    }

    public void Clear()
    {
        _entries.Clear();
        _gates.Clear();
    }

    private sealed record CacheEntry(
        object Value,
        Type ValueType,
        DateTimeOffset ExpiresAt);
}
