namespace CGrapher.App.Canvas;

/// <summary>Device resources cached per id, rebuilt only when the id's key changes; the least recently used entries can be trimmed away.</summary>
internal sealed class CanvasKeyedCache<TId, TKey, TValue>
    where TId : notnull
    where TValue : IDisposable
{
    // Trimming leaves headroom, so a cache at its limit is not sorted again on every new entry.
    private const double TrimRatio = .75;

    private readonly Dictionary<TId, Entry> entries = [];
    private long clock;

    public int Count => entries.Count;

    /// <summary>Cached value for the id, created from the key and state when missing or stale.</summary>
    public TValue GetOrCreate<TState>(TId id, TKey key, TState state, Func<TKey, TState, TValue> create)
    {
        clock++;
        if (entries.TryGetValue(id, out var entry))
        {
            entry.LastUse = clock;
            if (EqualityComparer<TKey>.Default.Equals(entry.Key, key))
            {
                return entry.Value;
            }

            entry.Value.Dispose();
            entries.Remove(id);
        }

        var value = create(key, state);
        entries[id] = new Entry(key, value, clock);
        return value;
    }

    /// <summary>Drops the entries whose object no longer exists.</summary>
    public void RemoveWhere(Func<TId, bool> isStale)
    {
        foreach (var id in entries.Keys.Where(isStale).ToArray())
        {
            entries[id].Value.Dispose();
            entries.Remove(id);
        }
    }

    /// <summary>Once the cache holds more than the capacity, drops the least recently used entries down to three quarters of it.</summary>
    public void Trim(int capacity)
    {
        if (entries.Count <= capacity)
        {
            return;
        }

        var keep = (int)(capacity * TrimRatio);
        foreach (var (id, entry) in entries.OrderBy(pair => pair.Value.LastUse).Take(entries.Count - keep).ToArray())
        {
            entry.Value.Dispose();
            entries.Remove(id);
        }
    }

    public void Clear()
    {
        foreach (var entry in entries.Values)
        {
            entry.Value.Dispose();
        }

        entries.Clear();
    }

    private sealed class Entry(TKey key, TValue value, long lastUse)
    {
        public TKey Key { get; } = key;

        public TValue Value { get; } = value;

        public long LastUse { get; set; } = lastUse;
    }
}
