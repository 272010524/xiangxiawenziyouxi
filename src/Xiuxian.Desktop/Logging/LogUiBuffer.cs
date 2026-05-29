namespace Xiuxian.Desktop.Logging;

/// <summary>环形缓冲 + 批量增量出队，避免每条日志重建整个 TextBox。</summary>
public sealed class LogUiBuffer
{
    private readonly object _lock = new();
    private readonly Queue<string> _pending = new();
    private readonly LinkedList<string> _lines = new();
    private readonly int _maxLines;

    public LogUiBuffer(int maxLines = 500) => _maxLines = maxLines;

    public void Enqueue(string line)
    {
        lock (_lock)
            _pending.Enqueue(line);
    }

    public void Clear()
    {
        lock (_lock)
        {
            _pending.Clear();
            _lines.Clear();
        }
    }

    /// <summary>丢弃未刷新的待处理行（非日志页时防止无限堆积）。</summary>
    public void DiscardPending()
    {
        lock (_lock)
            _pending.Clear();
    }

    /// <summary>合并待写入行并返回本批新增行（最新在前）。无更新时返回 null。</summary>
    public IReadOnlyList<string>? FlushBatchIncremental(int maxBatch = 100)
    {
        lock (_lock)
        {
            if (_pending.Count == 0)
                return null;

            var added = new List<string>(Math.Min(maxBatch, _pending.Count));
            var n = 0;
            while (_pending.Count > 0 && n < maxBatch)
            {
                var line = _pending.Dequeue();
                _lines.AddFirst(line);
                added.Add(line);
                while (_lines.Count > _maxLines)
                    _lines.RemoveLast();
                n++;
            }

            return added;
        }
    }

    public string Snapshot()
    {
        lock (_lock)
            return JoinLines();
    }

    private string JoinLines()
    {
        if (_lines.Count == 0)
            return string.Empty;

        var sb = new System.Text.StringBuilder(_lines.Count * 96);
        var first = true;
        foreach (var line in _lines)
        {
            if (!first)
                sb.AppendLine();
            sb.Append(line);
            first = false;
        }

        return sb.ToString();
    }
}
