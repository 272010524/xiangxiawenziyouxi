using System.Collections.Concurrent;
using System.Text;
using Xiuxian.Game.Abstractions.Social;

namespace Xiuxian.Game.Core.Social;

public sealed class GomokuService : IGomokuService
{
    private static readonly ConcurrentDictionary<string, GomokuState> Games = new();

    public Task<(bool Ok, string Reply)> PlayAsync(string wxId, string move, CancellationToken ct = default)
    {
        if (move.Equals("重新开始", StringComparison.OrdinalIgnoreCase) ||
            move.Equals("新局", StringComparison.OrdinalIgnoreCase))
        {
            Games[wxId] = new GomokuState();
            return Task.FromResult<(bool, string)>((true, RenderBoard(new GomokuState()) + "\n⚫新局，你执黑先手。【五子棋#列,行】"));
        }

        if (move.Equals("棋谱", StringComparison.OrdinalIgnoreCase) || move.Equals("盘面", StringComparison.OrdinalIgnoreCase))
        {
            var g = Games.GetOrAdd(wxId, _ => new GomokuState());
            return Task.FromResult<(bool, string)>((true, RenderBoard(g)));
        }

        var game = Games.GetOrAdd(wxId, _ => new GomokuState());
        var parts = move.Split(',', '，');
        if (parts.Length != 2 || !int.TryParse(parts[0].Trim(), out var col) || !int.TryParse(parts[1].Trim(), out var row))
            return Task.FromResult<(bool, string)>((false, "用法：【五子棋#列,行】1-15 或【五子棋#棋谱】"));

        col--; row--;
        if (col < 0 || col >= 15 || row < 0 || row >= 15)
            return Task.FromResult<(bool, string)>((false, "坐标 1-15"));
        if (game.Board[row, col] != 0)
            return Task.FromResult<(bool, string)>((false, "该点已有子"));

        game.Board[row, col] = 1;
        game.MoveCount++;
        if (CheckWin(game.Board, 1, row, col))
        {
            Games.TryRemove(wxId, out _);
            return Task.FromResult<(bool, string)>((true, RenderBoard(game) + "\n🎉黑棋五连，胜！"));
        }

        var (br, bc) = FindBestMove(game, 2);
        game.Board[br, bc] = 2;
        game.MoveCount++;
        if (CheckWin(game.Board, 2, br, bc))
        {
            Games.TryRemove(wxId, out _);
            return Task.FromResult<(bool, string)>((true, RenderBoard(game) + $"\n🤖白棋({bc + 1},{br + 1})五连，你败。"));
        }

        if (game.MoveCount >= 15 * 15)
        {
            Games.TryRemove(wxId, out _);
            return Task.FromResult<(bool, string)>((true, RenderBoard(game) + "\n和棋。"));
        }

        return Task.FromResult<(bool, string)>((true, RenderBoard(game) + $"\n你({col + 1},{row + 1}) 白({bc + 1},{br + 1})"));
    }

    private static (int Row, int Col) FindBestMove(GomokuState g, int player)
    {
        var bestScore = int.MinValue;
        var best = (7, 7);
        for (var r = 0; r < 15; r++)
        for (var c = 0; c < 15; c++)
        {
            if (g.Board[r, c] != 0) continue;
            if (!HasNeighbor(g.Board, r, c)) continue;
            var score = Evaluate(g.Board, r, c, player) + Evaluate(g.Board, r, c, player == 2 ? 1 : 2) / 2;
            if (score > bestScore) { bestScore = score; best = (r, c); }
        }

        if (bestScore == int.MinValue)
        {
            for (var r = 0; r < 15; r++)
            for (var c = 0; c < 15; c++)
                if (g.Board[r, c] == 0) return (r, c);
        }
        return best;
    }

    private static bool HasNeighbor(int[,] b, int r, int c)
    {
        for (var dr = -1; dr <= 1; dr++)
        for (var dc = -1; dc <= 1; dc++)
        {
            if (dr == 0 && dc == 0) continue;
            var nr = r + dr; var nc = c + dc;
            if (nr >= 0 && nr < 15 && nc >= 0 && nc < 15 && b[nr, nc] != 0) return true;
        }
        return false;
    }

    private static int Evaluate(int[,] b, int r, int c, int p)
    {
        b[r, c] = p;
        var score = 0;
        ReadOnlySpan<(int dr, int dc)> dirs = [(0, 1), (1, 0), (1, 1), (1, -1)];
        foreach (var (dr, dc) in dirs)
        {
            var len = CountLine(b, r, c, dr, dc, p);
            if (len >= 5) score += 100000;
            else if (len == 4) score += 8000;
            else if (len == 3) score += 400;
            else if (len == 2) score += 40;
        }
        b[r, c] = 0;
        return score;
    }

    private static int CountLine(int[,] b, int r, int c, int dr, int dc, int p)
    {
        var n = 1;
        for (var i = 1; i < 5; i++)
        {
            var nr = r + dr * i; var nc = c + dc * i;
            if (nr < 0 || nr >= 15 || nc < 0 || nc >= 15 || b[nr, nc] != p) break;
            n++;
        }
        for (var i = 1; i < 5; i++)
        {
            var nr = r - dr * i; var nc = c - dc * i;
            if (nr < 0 || nr >= 15 || nc < 0 || nc >= 15 || b[nr, nc] != p) break;
            n++;
        }
        return n;
    }

    private static bool CheckWin(int[,] b, int p, int r, int c)
    {
        ReadOnlySpan<(int dr, int dc)> dirs = [(0, 1), (1, 0), (1, 1), (1, -1)];
        foreach (var (dr, dc) in dirs)
            if (CountLine(b, r, c, dr, dc, p) >= 5) return true;
        return false;
    }

    private static string RenderBoard(GomokuState g)
    {
        var sb = new StringBuilder("   ");
        for (var c = 0; c < 15; c++) sb.Append($"{c + 1,2} ");
        sb.AppendLine();
        for (var r = 0; r < 15; r++)
        {
            sb.Append($"{r + 1,2} ");
            for (var c = 0; c < 15; c++)
                sb.Append(g.Board[r, c] switch { 0 => " · ", 1 => " ● ", 2 => " ○ ", _ => " ? " });
            sb.AppendLine();
        }
        return sb.ToString().TrimEnd();
    }

    private sealed class GomokuState
    {
        public int[,] Board { get; } = new int[15, 15];
        public int MoveCount { get; set; }
    }
}
