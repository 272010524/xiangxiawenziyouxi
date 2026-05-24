using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.DaoFruit;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Inventory;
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
        var st = LoadState(p);
        var cnt = InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), config.DaoFruits.FruitItem);
        return $"""
            =====🧙道果🧙=====
            持有：{config.GetItemName(config.DaoFruits.FruitItem)}×{cnt}
            今日已开：{st.OpenedToday}/{config.DaoFruits.DailyOpenLimit}
            =================
            【开启道果】随机获得修为/灵石/感悟/残卷/碎片
            """;
    }

    public async Task<(bool Ok, string Reply)> OpenDaoFruitAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, "请先【注册】");
        var st = LoadState(p);
        ResetDay(st);
        if (st.OpenedToday >= config.DaoFruits.DailyOpenLimit)
            return (false, $"今日开启上限 {config.DaoFruits.DailyOpenLimit}");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var item = config.DaoFruits.FruitItem;
        if (InventoryHelper.Get(inv, item) < 1) return (false, $"需要{config.GetItemName(item)}×1");
        inv[item] = InventoryHelper.Get(inv, item) - 1;
        if (inv[item] <= 0) inv.Remove(item);
        var drop = RollDrop();
        var msg = ApplyDrop(p, inv, drop);
        st.OpenedToday++;
        SaveState(p, st);
        InventoryHelper.Save(p, inv);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"🍑道果开启！{msg}");
    }

    private DaoFruitDropDef RollDrop()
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

    private string ApplyDrop(PlayerEntity p, Dictionary<string, int> inv, DaoFruitDropDef drop)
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
                return $"{config.GetItemName(drop.ItemKey)}×{drop.Count}";
            default:
                return "未知奖励";
        }
    }

    private sealed class DaoFruitDailyState
    {
        public string Day { get; set; } = "";
        public int OpenedToday { get; set; }
    }

    private static DaoFruitDailyState LoadState(PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.DaoFruitJson)) return new();
        try { return JsonSerializer.Deserialize<DaoFruitDailyState>(p.DaoFruitJson, JsonOpts) ?? new(); }
        catch { return new(); }
    }

    private static void SaveState(PlayerEntity p, DaoFruitDailyState s) =>
        p.DaoFruitJson = JsonSerializer.Serialize(s, JsonOpts);

    private static void ResetDay(DaoFruitDailyState s)
    {
        var today = DateTime.UtcNow.AddHours(8).ToString("yyyy-MM-dd");
        if (s.Day != today) { s.Day = today; s.OpenedToday = 0; }
    }
}
