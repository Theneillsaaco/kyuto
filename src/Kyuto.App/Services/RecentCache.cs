using System.Diagnostics.CodeAnalysis;

namespace Kyuto.App.Services;

/// <summary>
/// A dictionary that keeps the last <paramref name="capacity"/> entries written: the oldest goes out when it is full.
/// Not thread safe, its owner locks.
/// </summary>
internal sealed class RecentCache<TKey, TValue>(int capacity) where TKey : notnull
{
    private readonly OrderedDictionary<TKey, TValue> _entries = []; // oldest first

    public bool ContainsKey(TKey key) => _entries.ContainsKey(key);

    public bool TryGet(TKey key, [MaybeNullWhen(false)] out TValue value) => _entries.TryGetValue(key, out value);

    public void Set(TKey key, TValue value)
    {
        _entries.Remove(key); // written again: it is the newest now
        _entries.Add(key, value);

        while (_entries.Count > capacity)
            _entries.RemoveAt(0);
    }

    public void Remove(TKey key) => _entries.Remove(key);
}
