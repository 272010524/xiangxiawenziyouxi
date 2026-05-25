using System.Text;

namespace Xiuxian.Game.Commands.Formatting;

/// <summary>
/// 按微信聊天宽度排版菜单：三列短标签 + 全角空格对齐，避免自动换行截断指令。
/// </summary>
public static class WeChatMenuLayout
{
    /// <summary>单列显示宽度（含 🎐，约等于微信里 5 个汉字）。</summary>
    private const int ColWidth = 10;

    private const int Columns = 3;

    /// <summary>每行最大显示宽度，超出则减少列数（长标签独占一行）。</summary>
    private const int MaxLineWidth = 32;

    public static string Format(string version, IEnumerable<string> shortLabels)
    {
        var body = new StringBuilder();
        body.AppendLine($"v{version}");
        body.AppendLine("=======仙途菜单=======");

        foreach (var line in FormatGrid(shortLabels))
            body.AppendLine(line);

        body.AppendLine("  ╰┈┈┈┈┈┈┈┈┈┈┈╯");
        body.AppendLine("※ 上为简称，可直接发【简称】或【完整指令】");
        body.AppendLine("例【注册】【绑群】【止历练】【移图#2】【轮道】");
        return body.ToString().TrimEnd();
    }

    public static IEnumerable<string> FormatGrid(IEnumerable<string> labels)
    {
        var pending = new Queue<string>(labels);
        while (pending.Count > 0)
        {
            var row = new List<string>();
            while (row.Count < Columns && pending.Count > 0)
            {
                var next = pending.Peek();
                var tryRow = row.Count + 1;
                var lineWidth = tryRow * ColWidth;
                var longItem = DisplayWidth("🎐" + next) > ColWidth;

                if (longItem && row.Count == 0)
                {
                    row.Add(pending.Dequeue());
                    break;
                }

                if (lineWidth > MaxLineWidth && row.Count > 0)
                    break;

                row.Add(pending.Dequeue());
            }

            yield return BuildRow(row);
        }
    }

    private static string BuildRow(IReadOnlyList<string> cells)
    {
        if (cells.Count == 0) return "";
        if (cells.Count == 1 && DisplayWidth("🎐" + cells[0]) > ColWidth)
            return "🎐" + cells[0];

        var sb = new StringBuilder();
        for (var i = 0; i < cells.Count; i++)
        {
            sb.Append(PadCell(cells[i], ColWidth));
        }

        return sb.ToString();
    }

    private static string PadCell(string label, int targetWidth)
    {
        var cell = "🎐" + label;
        var w = DisplayWidth(cell);
        if (w >= targetWidth)
            return cell;
        return cell + new string('\u3000', (targetWidth - w + 1) / 2);
    }

    private static int DisplayWidth(string text)
    {
        var w = 0;
        foreach (var ch in text)
        {
            w += ch switch
            {
                <= '\u007f' => 1,
                >= '\uFF00' and <= '\uFFEF' => 2,
                _ => 2
            };
        }

        return w;
    }
}
