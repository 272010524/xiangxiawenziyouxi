namespace Xiuxian.Desktop.Logging;

/// <summary>环形缓冲 + 批量出队，避免每条日志重建整个 TextBox 导致卡顿。</summary>
public sealed class LogUiBuffer
{
    private readonly object _lock = new();
    private readonly Queue<string> _pending = new();
    private readonly LinkedList<string> _lines = new();
    private readonly int _maxLines;

    public LogUiBuffer(int maxLines = 2000) => _maxLines = maxLines;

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

    /// <summary>合并待写入行并返回完整文本（最新在上）。无更新时返回 null。</summary>
    public string? FlushBatch(int maxBatch = 100)
    {
        lock (_lock)
        {
            if (_pending.Count == 0)
                return null;

            var n = 0;
            while (_pending.Count > 0 && n < maxBatch)
            {
                _lines.AddFirst(_pending.Dequeue());
                while (_lines.Count > _maxLines)
                    _lines.RemoveLast();
                n++;
            }

            return JoinLines();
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
