using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Constitution;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.DaoFruit;
using Xiuxian.Game.Core.SpiritualRoot;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Domain;

public sealed class DomainGameplayService(XiuxianDbContext db, GameConfigStore config)
{
    public bool IsActive => DomainBonusCalculator.IsActive(config)
        && string.Equals(config.DomainDefinitions.Status, "active", StringComparison.OrdinalIgnoreCase);

    public async Task<string> ShowDomainQueryAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return "请先【注册】";
        if (!IsActive) return "领域系统配置未启用";
        var state = ConstitutionStateHelper.Load(p);
        var domain = ResolveDomainDef(state.DomainKey);
        var name = domain?.Name ?? "未选择";
        var soul = ResolveSoulCap(p);
        var gate1 = config.DomainHeartMethodRequirements.Activation.DomainLevel1;
        var gate2 = config.DomainHeartMethodRequirements.Activation.DomainLevel2;
        return $"""
            =====🌀领域查询🌀=====
            领域：【{name}】战斗等级 Lv.{state.DomainLevel}
            养成：源初段 {state.Tier1Progress}/9 · 神魔段 {state.Tier2Progress}/9
            展开：{(state.DomainEnabled ? "开启" : "关闭")}  魂力 {soul}/{ResolveMaxSoul(p)}
            1级展开：源初无上经≥{gate1.RequiredLevel}级 魂力≥{gate1.MinSoulToOpen} 每回合{gate1.SoulPerTurn}
            2级展开：神魔观想法≥{gate2.RequiredLevel}级 魂力≥{gate2.MinSoulToOpen} 每回合{gate2.SoulPerTurn}
            0级：无领域战斗效果（仅面板名称）
            ====================
            【领域选择#编号】【升级领域】【领域开】【领域关】
            """;
    }

    public async Task<(bool Ok, string Reply)> SelectDomainAsync(string wxId, int domainId, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, "请先【注册】");
        if (!IsActive) return (false, "领域系统未启用");
        if (p.Level < (config.DomainDefinitions.Economy?.MinLevel ?? 91))
            return (false, $"需要 Lv.{config.DomainDefinitions.Economy?.MinLevel ?? 91}");
        var def = config.DomainDefinitions.Domains.FirstOrDefault(d => d.Id == domainId);
        if (def is null) return (false, "领域编号无效，【领域查询】查看列表");
        if (!CanPickDomain(p, def.Key)) return (false, "当前变异灵根不可选择该领域");
        var state = ConstitutionStateHelper.Load(p);
        if (!string.IsNullOrEmpty(state.DomainKey) && state.DomainKey != def.Key)
        {
            var cost = config.DomainDefinitions.Economy?.ChangeAgainBoundTianjing ?? 3000;
            if (p.BoundTianJing < cost) return (false, $"更换领域需要绑定天晶×{cost}");
            p.BoundTianJing -= cost;
        }
        else if (string.IsNullOrEmpty(state.DomainKey))
        {
            var first = config.DomainDefinitions.Economy?.FirstSelectBoundTianjing ?? 500;
            if (p.BoundTianJing < first) return (false, $"首次选择领域需要绑定天晶×{first}");
            p.BoundTianJing -= first;
        }
        state.DomainKey = def.Key;
        p.ConstitutionKey = MapConstitutionKey(def.Key);
        ConstitutionStateHelper.Save(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"🌀已选择领域【{def.Name}】（体质称谓随领域，不加永久属性）");
    }

    public async Task<(bool Ok, string Reply)> UpgradeDomainProgressAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, "请先【注册】");
        if (!IsActive) return (false, "领域系统未启用");
        var state = ConstitutionStateHelper.Load(p);
        if (string.IsNullOrEmpty(state.DomainKey)) return (false, "请先【领域选择#编号】");
        var track = state.DomainLevel >= 1 && state.Tier1Progress >= config.DomainUpgradeProgression.Tier1.MaxSubLevel
            ? config.DomainUpgradeProgression.Tier2
            : config.DomainUpgradeProgression.Tier1;
        var progress = ReferenceEquals(track, config.DomainUpgradeProgression.Tier2)
            ? state.Tier2Progress
            : state.Tier1Progress;
        if (progress >= track.MaxSubLevel) return (false, "当前段养成已满");
        var next = progress + 1;
        var cost = track.SubLevelCosts.FirstOrDefault(c => c.ToLevel == next);
        if (cost is null) return (false, "升级配置缺失");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        if (p.Insight < cost.Insight) return (false, $"需要感悟×{cost.Insight}");
        if (p.SpiritCrystals < cost.SpiritCrystals) return (false, $"需要灵晶×{cost.SpiritCrystals}");
        if (InventoryHelper.Get(inv, track.ScrollItemKey) < cost.Scrolls)
            return (false, $"需要{config.GetItemName(track.ScrollItemKey)}×{cost.Scrolls}");
        if (InventoryHelper.Get(inv, track.ZhenjieItemKey) < cost.Zhenjie)
            return (false, $"需要{config.GetItemName(track.ZhenjieItemKey)}×{cost.Zhenjie}");
        p.Insight -= cost.Insight;
        p.SpiritCrystals -= cost.SpiritCrystals;
        InventoryHelper.Add(inv, track.ScrollItemKey, -cost.Scrolls);
        InventoryHelper.Add(inv, track.ZhenjieItemKey, -cost.Zhenjie);
        if (ReferenceEquals(track, config.DomainUpgradeProgression.Tier2))
            state.Tier2Progress = next;
        else
            state.Tier1Progress = next;
        if (state.Tier1Progress >= config.DomainUpgradeProgression.Tier1.MaxSubLevel && state.DomainLevel < 1)
            state.DomainLevel = 1;
        if (state.Tier2Progress >= config.DomainUpgradeProgression.Tier2.MaxSubLevel && state.DomainLevel < 2)
            state.DomainLevel = 2;
        ConstitutionStateHelper.Save(p, state);
        InventoryHelper.Save(p, inv);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        var (hp, atk, def, _, _) = DomainBonusCalculator.SumBonuses(p, config);
        return (true, $"🌀领域养成升至 {next}/{track.MaxSubLevel}（{track.HeartMethodDisplayName}段）\n累计属性约 生命+{hp} 攻击+{atk} 防御+{def}");
    }

    public async Task<(bool Ok, string Reply)> SetDomainEnabledAsync(string wxId, bool enabled, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, "请先【注册】");
        var state = ConstitutionStateHelper.Load(p);
        if (enabled)
        {
            var (ok, err) = CanOpenDomain(p, state);
            if (!ok) return (false, err ?? "无法展开领域");
        }
        state.DomainEnabled = enabled;
        ConstitutionStateHelper.Save(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, enabled ? "🌀领域已展开（全战斗生效；魂力不足自动关闭）" : "🌀领域已关闭");
    }

    public (bool Ok, string? Error) CanOpenDomain(PlayerEntity p, ConstitutionPlayerState state)
    {
        if (state.DomainLevel < 1) return (false, "领域战斗未激活，请先【升级领域】养成");
        var gate = state.DomainLevel >= 2
            ? config.DomainHeartMethodRequirements.Activation.DomainLevel2
            : config.DomainHeartMethodRequirements.Activation.DomainLevel1;
        var soul = ResolveSoulCap(p);
        if (soul < gate.MinSoulToOpen)
            return (false, $"魂力不足，展开需要≥{gate.MinSoulToOpen}（当前{soul}）");
        var hm = PlayerFlagsHelper.Load(p).KunlunHeartMethods;
        var lv = hm?.Levels.GetValueOrDefault(gate.HeartMethodKey) ?? 0;
        if (lv < gate.RequiredLevel)
            return (false, $"{gate.HeartMethodKey}需≥{gate.RequiredLevel}级（当前{lv}，见昆仑心法）");
        return (true, null);
    }

    private bool CanPickDomain(PlayerEntity p, string domainKey)
    {
        var flags = PlayerFlagsHelper.Load(p);
        var st = SpiritualRootGameplayStateHelper.Load(flags);
        var variant = st.MutatedRoot;
        if (string.IsNullOrEmpty(variant)) return true;
        var block = config.DomainRestrictions.Restrictions
            .FirstOrDefault(r => string.Equals(r.DomainKey, domainKey, StringComparison.OrdinalIgnoreCase));
        return block is null || !block.BlockedVariantRoots.Contains(variant, StringComparer.OrdinalIgnoreCase);
    }

    private DomainDefinitionDef? ResolveDomainDef(string? key) =>
        string.IsNullOrEmpty(key)
            ? null
            : config.DomainDefinitions.Domains.FirstOrDefault(d =>
                string.Equals(d.Key, key, StringComparison.OrdinalIgnoreCase));

    private static string MapConstitutionKey(string domainKey) => domainKey switch
    {
        "liudao_lunhui" => "huanggu",
        "wanfa_jieming" => "wuxing",
        "luling_xingtai" => "yuanling",
        "budong_mingwang" => "foxian",
        _ => "zhouling"
    };

    public static long ResolveMaxSoul(PlayerEntity p, GameConfigStore? config = null)
    {
        var baseSoul = 500L;
        if (config?.IsResourceEnergyActive == true)
        {
            var r = config.ResourceEnergyRules.SoulPower;
            baseSoul = r.Initial + Math.Max(0, p.Level - 91) * r.PerLevelFrom91;
            baseSoul = Math.Min(baseSoul, r.Cap);
        }
        else
            baseSoul = Math.Max(300, p.Insight / 10 + p.Level * 3L);
        var (_, _, _, _, soulCap) = config is not null ? DomainBonusCalculator.SumBonuses(p, config) : (0L, 0L, 0L, 0, 0);
        var kunlunSoul = config is not null ? KunlunHeartMethodService.SumBonuses(p, config).SoulCap : 0;
        var fruitSoul = DaoFruit.DaoFruitRewardHelper.GetSoulCapBonus(p);
        return baseSoul + soulCap + kunlunSoul + fruitSoul;
    }

    public static long ResolveSoulCap(PlayerEntity p, GameConfigStore? config = null) =>
        ResolveMaxSoul(p, config);
}
