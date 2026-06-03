using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.RunRing;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.Zhengfa;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using static Xiuxian.Game.Core.RunRing.RunRingBoxStateHelper;

namespace Xiuxian.Game.Core.RunRing;

public sealed class RunRingBoxService(XiuxianDbContext db, GameConfigStore config) : IRunRingBoxService
{
    private const string QiankunKey = "qiankun_box";
    private const string HongmengKey = "hongmeng_box";

    public async Task<string> ShowBoxHomeAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var flags = PlayerFlagsHelper.Load(p);
        var boxSt = Load(flags);
        EnsureWeek(boxSt);
        EnsureDaily(boxSt);
        PlayerFlagsHelper.Save(p, flags);

        var inv = InventoryHelper.Parse(p.InventoryJson);
        var qiankun = InventoryHelper.Get(inv, QiankunKey);
        var hongmeng = InventoryHelper.Get(inv, HongmengKey);
        var hmBox = config.RunRingBoxes.Boxes.FirstOrDefault(b => b.BoxKey == HongmengKey);
        var weeklyLimit = hmBox?.WeeklyOpenLimit ?? 10;
        var guaranteeEvery = hmBox?.GuaranteeEvery ?? 5;
        var untilGuarantee = guaranteeEvery - (boxSt.HongmengGuaranteeCounter % guaranteeEvery);
        var xianqiUsed = boxSt.HongmengXianqiDailyUsed ? "已使用" : "未使用";

        return $"""
            =====📦跑环宝盒📦=====
            🎁乾坤宝盒：{qiankun} 个（无每周开启上限）
            🎁鸿蒙宝盒：{hongmeng} 个
            📅本周鸿蒙已开：{boxSt.WeeklyHongmengOpened}/{weeklyLimit}
            ✨距鸿蒙仙气保底：还差 {untilGuarantee} 次开箱
            🧪今日鸿蒙仙气：{xianqiUsed}（每日{config.RunRingBoxes.HongmengXianqi.DailyUseLimit}次）
            ===============
            【使用乾坤宝盒】【使用乾坤宝盒#数量】
            【使用鸿蒙宝盒】【使用鸿蒙宝盒#数量】
            【使用鸿蒙仙气】
            """;
    }

    public async Task<(bool Ok, string Reply)> OpenQiankunBoxAsync(string wxId, int count, CancellationToken ct = default) =>
        await OpenBoxAsync(wxId, QiankunKey, count, ct);

    public async Task<(bool Ok, string Reply)> OpenHongmengBoxAsync(string wxId, int count, CancellationToken ct = default) =>
        await OpenBoxAsync(wxId, HongmengKey, count, ct);

    public async Task<(bool Ok, string Reply)> UseHongmengXianqiAsync(string wxId, CancellationToken ct = default)
    {
        if (!config.IsRunRingBoxesActive)
            return (false, "跑环宝盒配置未就绪");
        var p = await RequirePlayerAsync(wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var xCfg = config.RunRingBoxes.HongmengXianqi;
        var itemKey = xCfg.ItemKey;
        var inv = InventoryHelper.Parse(p.InventoryJson);
        if (InventoryHelper.Get(inv, itemKey) < 1)
            return (false, $"缺少{config.GetItemName(itemKey)}");

        var flags = PlayerFlagsHelper.Load(p);
        var boxSt = Load(flags);
        EnsureDaily(boxSt);
        if (boxSt.HongmengXianqiDailyUsed)
            return (false, $"今日已使用{config.GetItemName(itemKey)}（每日{xCfg.DailyUseLimit}次），请明日再试。");

        var pct = RunRingHongmengXianqiExpHelper.ResolvePercent(p.Level, xCfg);
        var gain = (long)(config.GetExpToNext(p.Level) * pct);
        if (gain <= 0) gain = 1;

        if (!InventoryHelper.TryRemove(inv, itemKey, 1))
            return (false, $"缺少{config.GetItemName(itemKey)}");
        InventoryHelper.Save(p, inv);

        boxSt.HongmengXianqiDailyUsed = true;
        AddRecord(boxSt, $"使用仙气 +{gain} 修为 Lv.{p.Level}");
        Save(flags, boxSt);
        PlayerFlagsHelper.Save(p, flags);

        p.Cultivation += gain;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        return (true,
            $"✨使用{config.GetItemName(itemKey)}×1\n修为+{gain:N0}（约为当前升级所需经验的{(int)(pct * 100)}%）\n今日仙气次数已用尽（0/{xCfg.DailyUseLimit}）");
    }

    private async Task<(bool Ok, string Reply)> OpenBoxAsync(string wxId, string boxKey, int count, CancellationToken ct)
    {
        if (!config.IsRunRingBoxesActive)
            return (false, "跑环宝盒配置未就绪");
        if (count < 1)
            return (false, "数量至少为 1");
        var p = await RequirePlayerAsync(wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);

        var boxDef = config.RunRingBoxes.Boxes.FirstOrDefault(b =>
            string.Equals(b.BoxKey, boxKey, StringComparison.OrdinalIgnoreCase));
        if (boxDef is null)
            return (false, "未知宝盒类型");

        var pool = config.RunRingBoxes.Pools.FirstOrDefault(p =>
            string.Equals(p.PoolKey, boxDef.RewardPoolKey, StringComparison.OrdinalIgnoreCase));
        if (pool is null || pool.Entries.Count == 0)
            return (false, "宝盒奖励池未配置");

        var inv = InventoryHelper.Parse(p.InventoryJson);
        if (InventoryHelper.Get(inv, boxKey) < count)
            return (false, $"{config.GetItemName(boxKey)}不足（需要×{count}）");

        var flags = PlayerFlagsHelper.Load(p);
        var boxSt = Load(flags);
        EnsureWeek(boxSt);

        if (boxDef.WeeklyOpenLimit is > 0 &&
            boxSt.WeeklyHongmengOpened + count > boxDef.WeeklyOpenLimit.Value)
        {
            return (false,
                $"本周{boxDef.DisplayName}开启已达上限（{boxSt.WeeklyHongmengOpened}/{boxDef.WeeklyOpenLimit}），无法再开{count}个");
        }

        var guaranteeCount = 0;
        if (boxDef.GuaranteeEvery is > 0 && !string.IsNullOrWhiteSpace(boxDef.GuaranteeItemKey))
        {
            var before = boxSt.HongmengGuaranteeCounter;
            var after = before + count;
            guaranteeCount = after / boxDef.GuaranteeEvery.Value - before / boxDef.GuaranteeEvery.Value;
            boxSt.HongmengGuaranteeCounter = after % boxDef.GuaranteeEvery.Value;
        }

        if (!InventoryHelper.TryRemove(inv, boxKey, count))
            return (false, $"{config.GetItemName(boxKey)}不足（需要×{count}）");

        var rewardLines = new List<string>();
        for (var i = 0; i < count; i++)
        {
            var entry = RollEntry(pool);
            rewardLines.Add(ApplyEntry(p, entry));
        }

        if (guaranteeCount > 0 && !string.IsNullOrWhiteSpace(boxDef.GuaranteeItemKey))
        {
            InventoryHelper.Add(inv, boxDef.GuaranteeItemKey, guaranteeCount);
            rewardLines.Add($"🎁保底{config.GetItemName(boxDef.GuaranteeItemKey)}×{guaranteeCount}");
        }

        InventoryHelper.Save(p, inv);

        if (boxDef.WeeklyOpenLimit is > 0)
            boxSt.WeeklyHongmengOpened += count;

        AddRecord(boxSt, $"开{boxDef.DisplayName}×{count}");
        Save(flags, boxSt);
        PlayerFlagsHelper.Save(p, flags);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        var weeklyNote = boxDef.WeeklyOpenLimit is > 0
            ? $"\n本周{boxDef.DisplayName}已开：{boxSt.WeeklyHongmengOpened}/{boxDef.WeeklyOpenLimit}"
            : "";
        var guaranteeNote = boxDef.GuaranteeEvery is > 0
            ? $"\n保底进度：{boxSt.HongmengGuaranteeCounter}/{boxDef.GuaranteeEvery}（再开{boxDef.GuaranteeEvery - boxSt.HongmengGuaranteeCounter}次得仙气）"
            : "";

        return (true,
            $"📦开启{boxDef.DisplayName}×{count}\n{string.Join("\n", rewardLines)}{weeklyNote}{guaranteeNote}");
    }

    private string ApplyEntry(PlayerEntity p, RunRingBoxRewardEntryDef entry)
    {
        var count = entry.MinCount >= entry.MaxCount
            ? entry.MinCount
            : Random.Shared.Next(entry.MinCount, entry.MaxCount + 1);
        return entry.RewardType switch
        {
            RunRingBoxRewardTypes.SpiritualSkillExp =>
                RunRingBoxRewardApplier.ApplySpiritualSkillExp(p, count, config),
            RunRingBoxRewardTypes.LifeSkillExp =>
                RunRingBoxRewardApplier.ApplyLifeSkillExp(p, entry.LifeSkillKey ?? entry.ItemKey, count, config),
            _ => RunRingBoxRewardApplier.ApplyItem(p, entry.ItemKey, count, config)
        };
    }

    private static RunRingBoxRewardEntryDef RollEntry(RunRingBoxRewardPoolDef pool)
    {
        var total = pool.Entries.Sum(e => e.Weight);
        var roll = Random.Shared.Next(total);
        var acc = 0;
        foreach (var e in pool.Entries)
        {
            acc += e.Weight;
            if (roll < acc) return e;
        }
        return pool.Entries[^1];
    }

    private async Task<PlayerEntity?> RequirePlayerAsync(string wxId, CancellationToken ct) =>
        await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
}
