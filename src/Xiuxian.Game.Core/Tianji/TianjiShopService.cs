using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Tianji;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.ExpeditionDungeons;
using Xiuxian.Game.Core.Gm;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Tianji;

public sealed class TianjiShopService(XiuxianDbContext db, GameConfigStore config) : ITianjiShopService
{
    public async Task<string> FormatMenuAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        var flags = PlayerFlagsHelper.Load(p);
        var sb = new StringBuilder();
        sb.AppendLine("=====🪐天机阁🪐=====");
        sb.AppendLine($"天机点：{flags.TianjiPoints}{config.TianjiShop.CurrencyLabel}");
        sb.AppendLine("【天机兑换#编号】或【天机兑换#编号#数量】");
        foreach (var e in config.TianjiShop.Entries.OrderBy(x => x.Id))
        {
            var limit = FormatLimit(e, flags);
            sb.AppendLine($"{e.Id}.{e.Name} {e.Price}{config.TianjiShop.CurrencyLabel}{limit}");
        }
        sb.AppendLine("====================");
        return sb.ToString().TrimEnd();
    }

    public async Task<(bool Ok, string Reply)> ExchangeAsync(
        string wxId, int entryId, int count, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var entry = config.TianjiShop.Entries.FirstOrDefault(e => e.Id == entryId);
        if (entry is null) return (false, "❌商品编号不存在");
        count = Math.Clamp(count, 1, 99);

        var flags = PlayerFlagsHelper.Load(p);
        var totalCost = entry.Price * count;
        if (flags.TianjiPoints < totalCost)
            return (false, $"❌天机点不足，需要{totalCost}{config.TianjiShop.CurrencyLabel}，当前{flags.TianjiPoints}");

        if (!CheckLimits(entry, flags, count, out var limitMsg))
            return (false, limitMsg);

        var rewardText = await ApplyRewardAsync(p, flags, entry, count, cancellationToken);
        flags.TianjiPoints -= totalCost;
        RecordPurchase(flags, entry, count);
        PlayerFlagsHelper.Save(p, flags);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"✅兑换【{entry.Name}】×{count} 成功，消耗{totalCost}{config.TianjiShop.CurrencyLabel}，剩余{flags.TianjiPoints}\n{rewardText}");
    }

    private async Task<string> ApplyRewardAsync(
        PlayerEntity p, PlayerFlagsState flags, TianjiShopEntryDef entry, int count, CancellationToken ct)
    {
        if (string.Equals(entry.Kind, "item", StringComparison.OrdinalIgnoreCase))
        {
            var key = entry.ItemKey ?? "";
            var inv = InventoryHelper.Parse(p.InventoryJson);
            InventoryHelper.Add(inv, key, entry.Count * count);
            InventoryHelper.Save(p, inv);
            await Task.CompletedTask;
            return $"获得 {config.GetItemName(key)}×{entry.Count * count}";
        }

        var typeKey = MapTimesType(entry.TimesType ?? "");
        var add = entry.TimesAmount * count;
        flags.TianjiRunBonuses ??= new Dictionary<string, int>();
        flags.TianjiRunBonuses[typeKey] = flags.TianjiRunBonuses.GetValueOrDefault(typeKey) + add;

        switch (typeKey)
        {
            case GmOpsConstants.RunNormalDungeon:
            case GmOpsConstants.RunHardDungeon:
            {
                var inv = InventoryHelper.Parse(p.InventoryJson);
                InventoryHelper.Add(inv, "fubenlingpai", add);
                InventoryHelper.Save(p, inv);
                break;
            }
            case GmOpsConstants.RunBattlefield:
                break;
            case GmOpsConstants.RunExpeditionDungeon:
            {
                var state = ExpeditionDungeonStateHelper.Load(p);
                ExpeditionDungeonStateHelper.EnsureWeekly(state);
                state.Normal.BonusWeeklyRuns += add;
                ExpeditionDungeonStateHelper.Save(p, state);
                break;
            }
        }

        await Task.CompletedTask;
        return $"天机次数 +{add}（{entry.Name}，字段 {typeKey}）";
    }

    private static string MapTimesType(string t) => t switch
    {
        "normal_dungeon" => GmOpsConstants.RunNormalDungeon,
        "hard_dungeon" => GmOpsConstants.RunHardDungeon,
        "battlefield" => GmOpsConstants.RunBattlefield,
        "expedition_dungeon" => GmOpsConstants.RunExpeditionDungeon,
        _ => t
    };

    private static bool CheckLimits(TianjiShopEntryDef entry, PlayerFlagsState flags, int count, out string msg)
    {
        msg = "";
        if (entry.LimitPeriod is null || entry.LimitCount is null) return true;
        var key = PurchaseKey(entry);
        var used = flags.TianjiPurchaseCounts.GetValueOrDefault(key);
        if (used + count > entry.LimitCount.Value)
        {
            msg = $"❌限购：{entry.LimitPeriod} 最多 {entry.LimitCount} 次";
            return false;
        }
        return true;
    }

    private static void RecordPurchase(PlayerFlagsState flags, TianjiShopEntryDef entry, int count)
    {
        if (entry.LimitPeriod is null || entry.LimitCount is null) return;
        var key = PurchaseKey(entry);
        flags.TianjiPurchaseCounts[key] = flags.TianjiPurchaseCounts.GetValueOrDefault(key) + count;
    }

    private static string PurchaseKey(TianjiShopEntryDef entry)
    {
        var period = entry.LimitPeriod switch
        {
            "weekly" => ISOWeek.GetWeekOfYear(DateTime.UtcNow).ToString(),
            _ => DateTime.UtcNow.ToString("yyyy-MM-dd")
        };
        return $"shop:{entry.Id}:{period}";
    }

    private static string FormatLimit(TianjiShopEntryDef entry, PlayerFlagsState flags)
    {
        if (entry.LimitPeriod is null || entry.LimitCount is null) return "";
        var used = flags.TianjiPurchaseCounts.GetValueOrDefault(PurchaseKey(entry));
        return $"（{entry.LimitPeriod} {used}/{entry.LimitCount}）";
    }
}
