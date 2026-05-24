using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.MapBoss;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Infrastructure.Data;
using static Xiuxian.Game.Core.MapBoss.CodexStateHelper;

namespace Xiuxian.Game.Core.MapBoss;

public sealed class MapBossService(XiuxianDbContext db, GameConfigStore config) : IMapBossService
{
    public async Task<(bool Ok, string Reply)> ChallengeBossAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var map = config.Maps.Maps.FirstOrDefault(m => m.Id == p.CurrentMapId);
        if (map is null) return (false, "地图无效");
        if (map.BossPower <= 0)
            return (false, "当前地图无守护兽，请移动到其他地图。");
        var snap = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config);
        if (snap.CombatPower < map.BossPower)
            return (false, $"战力不足 {snap.CombatPower}/{map.BossPower}");
        var cult = map.BossPower * 2;
        var stones = map.BossPower;
        p.Cultivation += cult;
        p.SpiritStones += stones;
        if (map.Id >= p.MaxMapUnlocked)
        {
            var next = config.Maps.Maps.FirstOrDefault(m => m.Id == map.Id + 1);
            if (next is not null) p.MaxMapUnlocked = next.Id;
        }
        var codex = config.Codex.Entries.Where(e => e.MapId == map.Id).ToList();
        var state = Load(p);
        var dropMsg = "";
        if (codex.Count > 0)
        {
            var pick = codex[Random.Shared.Next(codex.Count)];
            state.Shards[pick.Id] = state.Shards.GetValueOrDefault(pick.Id) + 1;
            dropMsg = $"\n📖图鉴碎片【{pick.Name}】+1";
        }
        Save(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"⚔击败【{map.Name}】守护兽！修为+{cult} 灵石+{stones}{dropMsg}\n已解锁至地图{p.MaxMapUnlocked}");
    }

    public async Task<string> ShowCodexAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        var state = Load(p);
        var lines = config.Codex.Entries.Select(e =>
        {
            var shards = state.Shards.GetValueOrDefault(e.Id);
            var on = state.Activated.Contains(e.Id) ? "✅" : "";
            return $"{e.Id}.【{e.Name}】地图{e.MapId} 碎片{shards}/3 {on}";
        });
        return $"""
            =====🧙图鉴🧙=====
            已解锁地图：1-{p.MaxMapUnlocked}
            {string.Join("\n", lines)}
            =================
            【图鉴背包】【激活图鉴#编号】集齐3碎片激活+{config.Codex.PotentialPerSet}潜能
            【挑战BOSS】当前地图守护兽
            """;
    }

    public async Task<string> ShowCodexBagAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        var state = Load(p);
        if (state.Shards.Count == 0) return "图鉴背包为空，【挑战BOSS】掉落碎片。";
        var lines = state.Shards.Select(kv =>
        {
            var e = config.Codex.Entries.FirstOrDefault(x => x.Id == kv.Key);
            return $"{kv.Key}.【{e?.Name ?? "?"}】×{kv.Value}";
        });
        return $"=====图鉴背包=====\n{string.Join("\n", lines)}";
    }

    public async Task<(bool Ok, string Reply)> ActivateCodexAsync(string wxId, int codexId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var entry = config.Codex.Entries.FirstOrDefault(e => e.Id == codexId);
        if (entry is null) return (false, "图鉴编号无效");
        var state = Load(p);
        if (state.Activated.Contains(codexId)) return (false, "已激活");
        if (state.Shards.GetValueOrDefault(codexId) < 3) return (false, "需要碎片×3");
        state.Shards[codexId] -= 3;
        if (state.Shards[codexId] <= 0) state.Shards.Remove(codexId);
        state.Activated.Add(codexId);
        p.UnallocatedPotential += config.Codex.PotentialPerSet;
        Save(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"✨激活【{entry.Name}】，潜能+{config.Codex.PotentialPerSet}");
    }
}
