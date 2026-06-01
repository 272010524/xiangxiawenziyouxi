using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Endgame;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Endgame;

public sealed class EndgameService(XiuxianDbContext db, GameConfigStore config) : IEndgameService
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public async Task<int> GetMaxLevelAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        return p is null ? 280 : GetMaxLevel(p, Load(p));
    }

    public async Task<string> ShowAscensionAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        var st = Load(p);
        var max = GetMaxLevel(p, st);
        var next = GetNextStage(st);
        var pathLine = st.PathKey switch
        {
            "creator" => "道途：创世祖神",
            "destroyer" => "道途：灭世祖魔",
            _ => "道途：未择"
        };
        var hint = next is null
            ? "🎉已达终局圆满，可继续积累修为。"
            : $"⏭下一突破：【{next.Title}】（{DescribeRequirement(next, st)}）";
        return $"""
            =====飞升境界=====
            👑{p.RealmName} Lv.{p.Level}/{config.Endgame.MaxLevel}
            当前等级上限：Lv.{max}
            {pathLine}
            {hint}
            【混沌突破】【宙主飞升】【选择道途#创世|灭世】【终局突破】
            ==================
            """;
    }

    public async Task<(bool Ok, string Reply)> BreakthroughAsync(string wxId, string stageKey, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var st = Load(p);
        var stage = config.Endgame.Stages.FirstOrDefault(s => s.Key.Equals(stageKey, StringComparison.OrdinalIgnoreCase));
        if (stage is null) return (false, "未知突破阶段");

        if (stage.Key == "path")
            return (false, "请使用【选择道途#创世】或【选择道途#灭世】");

        if (!CanBreak(stage, st))
            return (false, $"条件不足：{DescribeRequirement(stage, st)}");

        if (p.Level != stage.GateLevel)
            return (false, $"需要 Lv.{stage.GateLevel} 方可突破（当前 Lv.{p.Level}）");

        if (stage.CultivationCost > 0 && p.Cultivation < stage.CultivationCost)
            return (false, $"修为不足：{p.Cultivation}/{stage.CultivationCost}");

        if (stage.XianqiInsightCost > 0 && p.Insight < stage.XianqiInsightCost)
            return (false, $"感悟不足：{p.Insight}/{stage.XianqiInsightCost}");

        var inv = InventoryHelper.Parse(p.InventoryJson);
        foreach (var cost in stage.Items)
        {
            if (InventoryHelper.Get(inv, cost.Key) < cost.Count)
                return (false, $"缺少 {config.GetItemName(cost.Key)}×{cost.Count}");
        }

        if (stage.Key == "final")
        {
            var fragItem = st.PathKey == "destroyer" ? "modao_fragment" : "tiandao_fragment";
            if (InventoryHelper.Get(inv, fragItem) < stage.FragmentCount)
                return (false, $"缺少 {config.GetItemName(fragItem)}×{stage.FragmentCount}");
            if (stage.ShengeItem is not null && InventoryHelper.Get(inv, stage.ShengeItem) < stage.ShengeCount)
                return (false, $"缺少 {config.GetItemName(stage.ShengeItem)}×{stage.ShengeCount}");
            InventoryHelper.Add(inv, fragItem, -stage.FragmentCount);
            if (stage.ShengeItem is not null)
                InventoryHelper.Add(inv, stage.ShengeItem, -stage.ShengeCount);
        }

        foreach (var cost in stage.Items)
            InventoryHelper.Add(inv, cost.Key, -cost.Count);
        InventoryHelper.Save(p, inv);

        if (stage.CultivationCost > 0) p.Cultivation -= stage.CultivationCost;
        if (stage.XianqiInsightCost > 0) p.Insight -= stage.XianqiInsightCost;

        p.Level = stage.TargetLevel;
        p.RealmName = BuildRealmName(stage, st, p.Level);
        MarkStage(st, stage.Key);
        Save(p, st);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"✨【{stage.Title}】成功！\n👑{p.RealmName} Lv.{p.Level}");
    }

    public async Task<(bool Ok, string Reply)> ChoosePathAsync(string wxId, string pathLabel, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var st = Load(p);
        var stage = config.Endgame.Stages.FirstOrDefault(s => s.Key == "path");
        if (stage is null) return (false, "配置缺失");
        if (!st.Lord) return (false, "请先完成【宙主飞升】");
        if (st.PathKey is not null) return (false, "已择道途");
        if (p.Level != stage.GateLevel) return (false, $"需要 Lv.{stage.GateLevel}");

        var path = stage.Paths.FirstOrDefault(x =>
            x.Key.Equals(pathLabel, StringComparison.OrdinalIgnoreCase) ||
            x.Label.Equals(pathLabel, StringComparison.OrdinalIgnoreCase) ||
            x.Aliases.Any(a => a.Equals(pathLabel, StringComparison.OrdinalIgnoreCase)));
        if (path is null) return (false, "道途：创世 / 灭世");

        var inv = InventoryHelper.Parse(p.InventoryJson);
        if (InventoryHelper.Get(inv, path.FragmentItem) < path.FragmentCount)
            return (false, $"缺少 {config.GetItemName(path.FragmentItem)}×{path.FragmentCount}");
        InventoryHelper.Add(inv, path.FragmentItem, -path.FragmentCount);
        InventoryHelper.Save(p, inv);

        st.PathKey = path.Key;
        p.Level = stage.TargetLevel;
        p.RealmName = $"{path.RealmPrefix}·{SubRealm(p.Level)}";
        Save(p, st);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🌌择道【{path.Label}】成功！\n👑{p.RealmName} Lv.{p.Level}");
    }

    public async Task<string?> GetLevelCapMessageAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return null;
        var st = Load(p);
        var max = GetMaxLevel(p, st);
        if (p.Level < max) return null;
        var next = GetNextStage(st);
        return next is null
            ? "已达当前版本等级上限。"
            : $"已达 Lv.{max} 上限，请【{next.Title}】（发送 飞升境界 查看）";
    }

    private int GetMaxLevel(PlayerEntity p, EndgameState st)
    {
        if (config.IsRealmAscensionActive)
        {
            var flags = PlayerFlagsHelper.Load(p);
            if (!string.IsNullOrEmpty(flags.RealmBranch))
                return int.MaxValue;
            if (p.Level >= 281)
                return config.RealmAscension.AncestorAscension.GateLevel;
        }

        if (!st.Chaos) return 280;
        if (!st.Lord) return 310;
        if (st.PathKey is null) return 320;
        if (!st.Final) return 360;
        return 360;
    }

    private EndgameStageDef? GetNextStage(EndgameState st)
    {
        if (!st.Chaos) return Stage("chaos");
        if (!st.Lord) return Stage("lord");
        if (st.PathKey is null) return Stage("path");
        if (!st.Final) return Stage("final");
        return null;
    }

    private EndgameStageDef? Stage(string key) => config.Endgame.Stages.FirstOrDefault(s => s.Key == key);

    private static bool CanBreak(EndgameStageDef stage, EndgameState st) => stage.Key switch
    {
        "chaos" => !st.Chaos,
        "lord" => st.Chaos && !st.Lord,
        "final" => st.PathKey is not null && !st.Final,
        _ => false
    };

    private static void MarkStage(EndgameState st, string key)
    {
        switch (key)
        {
            case "chaos": st.Chaos = true; break;
            case "lord": st.Lord = true; break;
            case "final": st.Final = true; break;
        }
    }

    private static string BuildRealmName(EndgameStageDef stage, EndgameState st, int level) => stage.Key switch
    {
        "chaos" => $"{stage.RealmName}·{SubRealm(level)}",
        "lord" => $"{stage.RealmName}·{SubRealm(level)}",
        "final" => st.PathKey switch
        {
            "destroyer" => $"灭世祖魔{stage.RealmSuffix}",
            "creator" => $"创世祖神{stage.RealmSuffix}",
            _ => $"终局{stage.RealmSuffix}"
        },
        _ => stage.RealmName ?? "终局境"
    };

    private string DescribeRequirement(EndgameStageDef stage, EndgameState st)
    {
        if (stage.Key == "path")
            return "Lv.320 择道 + 碎片×50";
        var parts = new List<string> { $"Lv.{stage.GateLevel}" };
        if (stage.CultivationCost > 0) parts.Add($"修为×{stage.CultivationCost}");
        if (stage.XianqiInsightCost > 0) parts.Add($"感悟×{stage.XianqiInsightCost}");
        foreach (var i in stage.Items)
            parts.Add($"{config.GetItemName(i.Key)}×{i.Count}");
        if (stage.Key == "final" && st.PathKey is not null)
        {
            var frag = st.PathKey == "destroyer" ? "modao_fragment" : "tiandao_fragment";
            parts.Add($"{config.GetItemName(frag)}×{stage.FragmentCount}");
            if (stage.ShengeItem is not null)
                parts.Add($"{config.GetItemName(stage.ShengeItem)}×{stage.ShengeCount}");
        }
        return string.Join(" ", parts);
    }

    private static string SubRealm(int level) => level switch
    {
        < 290 => "前期",
        < 300 => "中期",
        < 310 => "后期",
        < 330 => "前期",
        < 350 => "中期",
        _ => "后期"
    };

    private sealed class EndgameState
    {
        public bool Chaos { get; set; }
        public bool Lord { get; set; }
        public bool Final { get; set; }
        public string? PathKey { get; set; }
    }

    private static EndgameState Load(PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.EndgameJson)) return new();
        try { return JsonSerializer.Deserialize<EndgameState>(p.EndgameJson, JsonOpts) ?? new(); }
        catch { return new(); }
    }

    private static void Save(PlayerEntity p, EndgameState s) =>
        p.EndgameJson = JsonSerializer.Serialize(s, JsonOpts);
}
