using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Combat;
using Xiuxian.Game.Abstractions.MapBoss;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Zhengfa;
using Xiuxian.Infrastructure.Data;
using static Xiuxian.Game.Core.MapBoss.CodexStateHelper;

namespace Xiuxian.Game.Core.MapBoss;

public sealed class MapBossService(XiuxianDbContext db, GameConfigStore config, IRealtimeCombatService combat) : IMapBossService
{
    public Task<(bool Ok, string Reply)> ChallengeBossAsync(string wxId, CancellationToken cancellationToken = default) =>
        combat.StartBossFightAsync(wxId, cancellationToken);

    public async Task<string> ShowCodexAsync(string wxId, int page = 1, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var state = Load(p);
        var shardsNeeded = Math.Max(1, config.Codex.ShardsPerEntry);

        var mapGroups = config.Codex.Entries
            .Where(e => e.MapId <= p.MaxMapUnlocked)
            .GroupBy(e => e.MapId)
            .OrderBy(g => g.Key)
            .ToList();

        if (mapGroups.Count == 0)
            return "❗尚未解锁可收录图鉴的地图，请先【挑战BOSS】推进战区。";

        var totalPages = mapGroups.Count;
        page = Math.Clamp(page, 1, totalPages);
        var group = mapGroups[page - 1];
        var mapName = config.Maps.Maps.FirstOrDefault(m => m.Id == group.Key)?.Name ?? $"地图{group.Key}";

        var lines = group.Select(e =>
        {
            var shards = state.Shards.GetValueOrDefault(e.Id);
            var on = state.Activated.Contains(e.Id) ? "✅" : "";
            var stat = FormatStat(e);
            var story = string.IsNullOrWhiteSpace(e.Story) ? "" : $"\n   📜{e.Story}";
            return $"   {e.Id}.{e.Name} {stat} 碎片{shards}/{shardsNeeded}{on}{story}";
        });

        var allOn = group.All(e => state.Activated.Contains(e.Id));
        var setClaimed = state.MapSetClaimed.Contains(group.Key);
        var setLine = allOn
            ? setClaimed
                ? $"集齐奖励：潜能+{config.Codex.PotentialPerMapSet}（已领取）"
                : $"集齐奖励：潜能+{config.Codex.PotentialPerMapSet}（【激活图鉴#编号】三件后自动发放）"
            : "集齐奖励：潜能+" + config.Codex.PotentialPerMapSet + "[未激活]";

        return $"""
            =====🧙征伐图鉴·{ZhengfaTexts.ServerName}服🧙=====
            【{mapName}】（第{page}/{totalPages}页）
            {string.Join("\n", lines)}
            {setLine}
            =================
            【图鉴#{Math.Min(page + 1, totalPages)}】翻页
            【图鉴背包】碎片明细
            【激活图鉴#编号】单条+{config.Codex.PotentialPerSet}潜能
            ❗未解锁地图不显示图鉴
            """;
    }

    public async Task<string> ShowCodexBagAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var state = Load(p);
        if (state.Shards.Count == 0)
            return "图鉴背包为空。【挑战BOSS】可掉落征伐图鉴碎片。";

        var lines = state.Shards
            .OrderBy(kv => kv.Key)
            .Select(kv =>
            {
                var e = config.Codex.Entries.FirstOrDefault(x => x.Id == kv.Key);
                var map = e is null ? "?" : config.Maps.Maps.FirstOrDefault(m => m.Id == e.MapId)?.Name ?? $"图{e.MapId}";
                var story = e?.Story is { Length: > 0 } s ? $"\n   📜{s}" : "";
                return $"{kv.Key}.【{e?.Name ?? "?"}】×{kv.Value}（{map}）{story}";
            });
        return $"""
            =====🧙图鉴背包🧙=====
            {string.Join("\n", lines)}
            【图鉴】按地图浏览
            【激活图鉴#编号】
            """;
    }

    public async Task<(bool Ok, string Reply)> ActivateCodexAsync(string wxId, int codexId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var entry = config.Codex.Entries.FirstOrDefault(e => e.Id == codexId);
        if (entry is null) return (false, "图鉴编号无效");
        if (entry.MapId > p.MaxMapUnlocked)
            return (false, "尚未抵达该地图，无法激活图鉴。");

        var state = Load(p);
        var need = Math.Max(1, config.Codex.ShardsPerEntry);
        if (state.Activated.Contains(codexId)) return (false, "已激活");
        if (state.Shards.GetValueOrDefault(codexId) < need) return (false, $"需要碎片×{need}");

        state.Shards[codexId] -= need;
        if (state.Shards[codexId] <= 0) state.Shards.Remove(codexId);
        state.Activated.Add(codexId);
        p.UnallocatedPotential += config.Codex.PotentialPerSet;

        var mapEntries = config.Codex.Entries.Where(e => e.MapId == entry.MapId).Select(e => e.Id).ToHashSet();
        var mapComplete = mapEntries.All(id => state.Activated.Contains(id));
        var extra = "";
        if (mapComplete && !state.MapSetClaimed.Contains(entry.MapId))
        {
            state.MapSetClaimed.Add(entry.MapId);
            p.UnallocatedPotential += config.Codex.PotentialPerMapSet;
            var mapName = config.Maps.Maps.FirstOrDefault(m => m.Id == entry.MapId)?.Name ?? "该地图";
            extra = $"\n🎉【{mapName}】图鉴全集齐，潜能+{config.Codex.PotentialPerMapSet}";
        }

        Save(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        var stat = FormatStat(entry);
        return (true, $"✨激活【{entry.Name}】{stat}，潜能+{config.Codex.PotentialPerSet}\n📖{entry.Story}{extra}");
    }

    private static string FormatStat(Content.Models.CodexEntryDef e)
    {
        var parts = new List<string>();
        if (e.Hp > 0) parts.Add($"生命+{e.Hp}");
        if (e.Attack > 0) parts.Add($"攻击+{e.Attack}");
        if (e.Defense > 0) parts.Add($"防御+{e.Defense}");
        return parts.Count > 0 ? string.Join(" ", parts) : "";
    }
}
