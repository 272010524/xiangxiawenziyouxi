using System.Text.Json;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.MapBoss;

public static class CodexStateHelper
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public static CodexState Load(PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.CodexJson) || p.CodexJson == "{}")
            return new CodexState();
        try { return JsonSerializer.Deserialize<CodexState>(p.CodexJson, JsonOpts) ?? new(); }
        catch { return new CodexState(); }
    }

    public static void Save(PlayerEntity p, CodexState s) =>
        p.CodexJson = JsonSerializer.Serialize(s, JsonOpts);

    public sealed class CodexState
    {
        public HashSet<int> Activated { get; set; } = [];
        public HashSet<int> MapSetClaimed { get; set; } = [];
        public Dictionary<int, int> Shards { get; set; } = new();
    }
}
