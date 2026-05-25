using System.Collections.Concurrent;

namespace Xiuxian.Desktop.Config;

internal sealed class ConfigFormLoadCache
{
    private readonly ConcurrentDictionary<string, CacheEntry> _entries = new(StringComparer.OrdinalIgnoreCase);

    public bool TryGet(string fileName, long fileTicksUtc, out List<ConfigFormFieldRow>? rows)
    {
        if (_entries.TryGetValue(fileName, out var e) && e.FileTicksUtc == fileTicksUtc)
        {
            rows = e.Rows;
            return true;
        }

        rows = null;
        return false;
    }

    public void Set(string fileName, long fileTicksUtc, List<ConfigFormFieldRow> rows) =>
        _entries[fileName] = new CacheEntry(fileTicksUtc, rows);

    public void Invalidate(string fileName) => _entries.TryRemove(fileName, out _);

    private sealed record CacheEntry(long FileTicksUtc, List<ConfigFormFieldRow> Rows);
}
