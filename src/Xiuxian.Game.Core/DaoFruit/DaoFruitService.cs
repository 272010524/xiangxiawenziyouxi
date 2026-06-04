using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.DaoFruit;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.DaoFruit;

public sealed class DaoFruitService(XiuxianDbContext db, GameConfigStore config) : IDaoFruitService
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public async Task<string> ShowDaoFruitHelpAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return "请先【注册】";
        var itemKey = ResolveFruitItemKey();
        var cnt = InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), itemKey);
        var flags = PlayerFlagsHelper.Load(p);
        flags.TimeSpace ??= new TimeSpacePlayerState();
        var poolNote = config.IsDaoFruitPoolsActive
            ? "昆仑山2万战力兑换；开启无上限；单次仅一件"
            : $"今日已开：{LoadLegacyState(p).OpenedToday}/{config.DaoFruits.DailyOpenLimit}";
        return $"""
            =====🧙道果🧙=====
            持有：{config.GetItemName(itemKey)}×{cnt}
            {poolNote}
            时间果实累计：{flags.TimeSpace.TimeFruitCount}/100 → 时间之力/回溯
            空间果实累计：{flags.TimeSpace.SpaceFruitCount}/100 → 空间之力/神威
            =================
            【开启道果】
            """;
    }

    public async Task<(bool Ok, string Reply)> OpenDaoFruitAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, "请先【注册】");
        var itemKey = ResolveFruitItemKey();
        var inv = InventoryHelper.Parse(p.InventoryJson);
        if (InventoryHelper.Get(inv, itemKey) < 1)
            return (false, $"需要{config.GetItemName(itemKey)}×1");
        inv[itemKey] = InventoryHelper.Get(inv, itemKey) - 1;
        if (inv[itemKey] <= 0) inv.Remove(itemKey);

        string msg;
        if (config.IsDaoFruitPoolsActive)
        {
            var drop = RollPoolDrop();
            msg = ApplyPoolDrop(p, inv, drop);
            var flags = PlayerFlagsHelper.Load(p);
            if (drop.ItemKey is not null)
                TimeSpaceCombatPassives.AccumulateFruit(flags, drop.ItemKey, drop.ItemCount, config);
            PlayerFlagsHelper.Save(p, flags);
        }
        else
        {
            var st = LoadLegacyState(p);
            ResetDay(st);
            if (st.OpenedToday >= config.DaoFruits.DailyOpenLimit)
                return (false, $"今日开启上限 {config.DaoFruits.DailyOpenLimit}");
            var drop = RollLegacyDrop();
            msg = ApplyLegacyDrop(p, inv, drop);
            st.OpenedToday++;
            SaveLegacyState(p, st);
        }

        InventoryHelper.Save(p, inv);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"🍑道果开启！{msg}");
    }

    private string ResolveFruitItemKey() =>
        config.IsDaoFruitPoolsActive ? config.DaoFruitPools.FruitItemKey : config.DaoFruits.FruitItem;

    private DaoFruitPoolDropDef RollPoolDrop()
    {
        var total = config.DaoFruitPools.Drops.Sum(d => d.WeightPercent);
        var roll = Random.Shared.Next(Math.Max(1, total));
        var acc = 0;
        foreach (var d in config.DaoFruitPools.Drops)
        {
            acc += d.WeightPercent;
            if (roll < acc) return d;
        }
        return config.DaoFruitPools.Drops[0];
    }

    private string ApplyPoolDrop(PlayerEntity p, Dictionary<string, int> inv, DaoFruitPoolDropDef drop)
    {
        switch (drop.GrantType)
        {
            case "soul":
                DaoFruitRewardHelper.GrantSoulCap(p, drop.SoulBonus);
                return $"【{drop.TierLabel}魂果】魂力上限+{drop.SoulBonus}";
            case "item" when !string.IsNullOrEmpty(drop.ItemKey):
                InventoryHelper.Add(inv, drop.ItemKey, drop.ItemCount);
                return $"{config.GetItemName(drop.ItemKey)}×{drop.ItemCount}";
            case "buff_double_exp_1h":
                DaoFruitRewardHelper.GrantDoubleExpHours(p, 1);
                return $"{drop.DisplayName}（1小时内修为×2）";
            case "buff_double_exp_3h":
                DaoFruitRewardHelper.GrantDoubleExpHours(p, 3);
                return $"{drop.DisplayName}（3小时内修为×2）";
            case "buff_double_exp_1d":
                DaoFruitRewardHelper.GrantDoubleExpHours(p, 24);
                return $"{drop.DisplayName}（24小时内修为×2）";
            default:
                return drop.DisplayName;
        }
    }

    private DaoFruitDropDef RollLegacyDrop()
    {
        var total = config.DaoFruits.Drops.Sum(d => d.Weight);
        var roll = Random.Shared.Next(total);
        foreach (var d in config.DaoFruits.Drops)
        {
            roll -= d.Weight;
            if (roll < 0) return d;
        }
        return config.DaoFruits.Drops[0];
    }

    private static string ApplyLegacyDrop(PlayerEntity p, Dictionary<string, int> inv, DaoFruitDropDef drop)
    {
        var amount = drop.Max > drop.Min ? Random.Shared.NextInt64(drop.Min, drop.Max + 1) : drop.Min;
        switch (drop.Type)
        {
            case "cultivation":
                p.Cultivation += amount;
                return $"修为+{amount}";
            case "spiritStones":
                p.SpiritStones += amount;
                return $"灵石+{amount}";
            case "insight":
                p.Insight += amount;
                return $"感悟+{amount}";
            case "boundTianJing":
                p.BoundTianJing += amount;
                return $"绑定天晶+{amount}";
            case "item" when drop.ItemKey is not null:
                InventoryHelper.Add(inv, drop.ItemKey, drop.Count);
                return $"{drop.ItemKey}×{drop.Count}";
            default:
                return "未知奖励";
        }
    }

    private sealed class DaoFruitDailyState
    {
        public string Day { get; set; } = "";
        public int OpenedToday { get; set; }
    }

    private static DaoFruitDailyState LoadLegacyState(PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.DaoFruitJson)) return new();
        try { return JsonSerializer.Deserialize<DaoFruitDailyState>(p.DaoFruitJson, JsonOpts) ?? new(); }
        catch { return new(); }
    }

    private static void SaveLegacyState(PlayerEntity p, DaoFruitDailyState s) =>
        p.DaoFruitJson = JsonSerializer.Serialize(s, JsonOpts);

    private static void ResetDay(DaoFruitDailyState s)
    {
        var today = DateTime.UtcNow.AddHours(8).ToString("yyyy-MM-dd");
        if (s.Day != today) { s.Day = today; s.OpenedToday = 0; }
    }
}
