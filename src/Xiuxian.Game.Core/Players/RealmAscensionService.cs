using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Players;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Zhengfa;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Players;

public sealed class RealmAscensionService(XiuxianDbContext db, GameConfigStore config) : IRealmAscensionService
{
    public async Task<string> ShowRealmAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return ZhengfaTexts.NeedRegister;

        var flags = PlayerFlagsHelper.Load(p);
        var display = RealmAscensionHelper.ResolveRealmName(config, p);
        var need = config.GetExpToNext(p.Level);
        var bonus = RealmBonusCalculator.GetTotalBonusPercent(config, p.Level);
        var costs = RealmAscensionHelper.GetCostsForLevelUpFrom(config, p.Level);
        var costLine = costs.Count == 0
            ? "升级材料：无"
            : $"升级材料：{string.Join(" ", costs.Select(c => $"{config.GetItemName(c.ItemKey)}×{c.Count}"))}";

        var branchLine = flags.RealmBranch switch
        {
            RealmItemKeys.AncestorPathCreator => "道途：创世祖神",
            RealmItemKeys.AncestorPathDestroyer => "道途：灭世祖魔",
            _ when flags.PendingAncestorChoice => "道途：待选择（请回复祖神境界#创世祖神 或 祖神境界#灭世祖魔）",
            _ => "道途：未择"
        };

        if (p.Level >= 361)
            branchLine += $"（{display}）";

        return $"""
            =====境界=====
            👑{display}
            Lv.{p.Level} 修为 {p.Cultivation}/{need}
            {branchLine}
            {(bonus > 0 ? $"境界加成：+{bonus:0.##}%" : "")}
            {costLine}
            【升级】提升等级
            ==================
            """;
    }

    public async Task<(bool Ok, string Reply)> ChooseAncestorAsync(
        string wxId,
        string pathLabel,
        CancellationToken cancellationToken = default)
    {
        if (!RealmAscensionHelper.IsActive(config))
            return (false, "祖神境界尚未开放");

        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);

        var flags = PlayerFlagsHelper.Load(p);
        if (!string.IsNullOrEmpty(flags.RealmBranch))
            return (false, "❌已选择祖神道途");
        if (p.Level != config.RealmAscension.AncestorAscension.GateLevel)
            return (false, $"❌需要 Lv.{config.RealmAscension.AncestorAscension.GateLevel} 方可择道");

        var needExp = config.GetExpToNext(p.Level);
        if (p.Cultivation < needExp)
            return (false, "❌修为不足，请先积累修为");

        if (!flags.PendingAncestorChoice)
            return (false, "❌请先发送【升级】确认祖神材料");

        var path = config.RealmAscension.AncestorAscension.Paths.FirstOrDefault(x =>
            x.Key.Equals(pathLabel, StringComparison.OrdinalIgnoreCase) ||
            x.Label.Equals(pathLabel, StringComparison.OrdinalIgnoreCase) ||
            x.Aliases.Any(a => a.Equals(pathLabel, StringComparison.OrdinalIgnoreCase)));
        if (path is null)
            return (false, "请回复：祖神境界#创世祖神 或 祖神境界#灭世祖魔");

        var costs = config.RealmAscension.AncestorAscension.Costs;
        if (!RealmAscensionHelper.HasMaterials(p, costs))
            return (false, RealmAscensionHelper.FormatMissingMaterials(config, costs));

        p.Cultivation -= needExp;
        RealmAscensionHelper.DeductMaterials(p, costs);
        flags.RealmBranch = path.Key;
        flags.PendingAncestorChoice = false;
        p.Level = config.RealmAscension.AncestorAscension.TargetLevel;
        PlayerFlagsHelper.Save(p, flags);
        RealmAscensionHelper.ApplyAncestorLevelGains(p, config);
        RealmAscensionHelper.SyncRealmName(p, config);

        var inv = InventoryHelper.Parse(p.InventoryJson);
        InventoryHelper.Add(inv, path.RewardItemKey, path.RewardCount);
        InventoryHelper.Save(p, inv);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        return (true, $"""
            🌌择道【{path.Label}】成功！
            👑{p.RealmName} Lv.{p.Level}
            🎁获得 {config.GetItemName(path.RewardItemKey)}×{path.RewardCount}
            """);
    }

}
