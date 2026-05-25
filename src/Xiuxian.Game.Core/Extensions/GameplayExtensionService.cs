using System.Collections.Concurrent;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Daily;
using Xiuxian.Game.Abstractions.Extensions;
using Xiuxian.Game.Abstractions.Combat;
using Xiuxian.Game.Abstractions.Social;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Cooldown;
using Xiuxian.Game.Core.Economy;
using Xiuxian.Game.Core.Equipment;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.Zhengfa;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Extensions;

public sealed class GameplayExtensionService(
    XiuxianDbContext db,
    GameConfigStore config,
    ICooldownService cooldown,
    IRealtimeCombatService combat,
    IHireMercenaryService hire,
    IGomokuService gomoku,
    IImageSignInService imageSignIn) : IGameplayExtensionService
{

    public async Task<string> ShowHardMapsAsync(string wxId, int page, CancellationToken ct = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return ZhengfaTexts.NeedRegister;
        const int per = 7;
        var maps = config.HardMaps.Maps.OrderBy(m => m.Id).ToList();
        var total = Math.Max(1, (int)Math.Ceiling(maps.Count / (double)per));
        page = Math.Clamp(page, 1, total);
        var slice = maps.Skip((page - 1) * per).Take(per);
        var lines = slice.Select(m =>
            $"{m.Id}.【{m.Name}】Lv.{m.UnlockLevel} {m.Recommend}\nBOSS {m.BossName} 战力{m.BossPower} →困难本#{m.HardDungeonId}");
        return $"""
            =====💀{config.HardMaps.Zone}（28图）=====
            {string.Join("\n", lines)}
            【困难地图#{Math.Min(page + 1, total)}】翻页
            【移动困难地图#编号】【进入困难副本#id】
            """;
    }

    public async Task<(bool Ok, string Reply)> MoveHardMapAsync(string wxId, int mapId, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var map = config.HardMaps.Maps.FirstOrDefault(m => m.Id == mapId);
        if (map is null) return (false, "困难地图不存在（编号 85-112）");
        if (p.Level < map.UnlockLevel) return (false, $"需要 Lv.{map.UnlockLevel}");
        var remain = cooldown.GetRemaining(p, "moveMap", config.Cooldowns.MoveMapSeconds);
        if (remain is { } r && r > TimeSpan.Zero)
            return (false, $"移动冷却 {(int)r.TotalSeconds} 秒");
        var (cdOk, cdErr) = cooldown.TryUse(p, "moveMap", config.Cooldowns.MoveMapSeconds);
        if (!cdOk) return (false, cdErr ?? "冷却中");
        p.CurrentMapId = mapId;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"📍进入【{map.Name}】困难秘境\n【挑战BOSS】守关兽 · 【进入困难副本#{map.HardDungeonId}】");
    }

    public async Task<string> ShowZodiacAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var flags = PlayerFlagsHelper.Load(p);
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var lines = config.Zodiac.Signs.Select(s =>
        {
            var frag = InventoryHelper.Get(inv, s.FragmentItemKey);
            var owned = flags.ZodiacOwned.Contains(s.Key) ? "✅" : "";
            return $"{s.Name}({s.Key}) 碎片{frag}/{config.Zodiac.FragmentsRequired} {owned}{s.Desc}";
        });
        return $"""
            =====🐲守护生肖=====
            集齐30碎片【合成生肖#rat】等
            {string.Join("\n", lines)}
            """;
    }

    public async Task<(bool Ok, string Reply)> ComposeZodiacAsync(string wxId, string signKey, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var sign = config.Zodiac.Signs.FirstOrDefault(s =>
            s.Key.Equals(signKey, StringComparison.OrdinalIgnoreCase) ||
            s.Name.Contains(signKey, StringComparison.Ordinal));
        if (sign is null) return (false, "生肖不存在");
        var flags = PlayerFlagsHelper.Load(p);
        if (flags.ZodiacOwned.Contains(sign.Key)) return (false, $"已拥有【{sign.Name}】");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var need = config.Zodiac.FragmentsRequired;
        if (InventoryHelper.Get(inv, sign.FragmentItemKey) < need)
            return (false, $"需要{config.GetItemName(sign.FragmentItemKey)}×{need}");
        inv[sign.FragmentItemKey] = InventoryHelper.Get(inv, sign.FragmentItemKey) - need;
        if (inv[sign.FragmentItemKey] <= 0) inv.Remove(sign.FragmentItemKey);
        InventoryHelper.Save(p, inv);
        flags.ZodiacOwned.Add(sign.Key);
        PlayerFlagsHelper.Save(p, flags);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"🐲合成【{sign.Name}】！守护加成+{sign.GuardBonusPct}%（战力结算已计入）");
    }

    public async Task<string> ShowDivineWeaponsAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var flags = PlayerFlagsHelper.Load(p);
        var owned = flags.DivineWeaponKey is null ? "未锻造" : config.DivineWeapons.TianShenBing
            .Concat(config.DivineWeapons.MoShenBing)
            .FirstOrDefault(w => w.Key == flags.DivineWeaponKey)?.Name ?? flags.DivineWeaponKey;
        var sb = new StringBuilder();
        sb.AppendLine($"=====⚔神兵（需Lv.{config.DivineWeapons.MinLevel}）=====");
        sb.AppendLine($"当前：{owned}");
        foreach (var w in config.DivineWeapons.TianShenBing)
            sb.AppendLine($"天神·{w.Name}【锻造神兵#{w.Key}】攻{w.Attack}");
        foreach (var w in config.DivineWeapons.MoShenBing)
            sb.AppendLine($"魔神·{w.Name}【锻造神兵#{w.Key}】攻{w.Attack}");
        return sb.ToString();
    }

    public async Task<(bool Ok, string Reply)> ForgeDivineWeaponAsync(string wxId, string weaponKey, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (p.Level < config.DivineWeapons.MinLevel) return (false, $"需要 Lv.{config.DivineWeapons.MinLevel}");
        var w = config.DivineWeapons.TianShenBing.Concat(config.DivineWeapons.MoShenBing)
            .FirstOrDefault(x => x.Key.Equals(weaponKey, StringComparison.OrdinalIgnoreCase));
        if (w is null) return (false, "神兵不存在");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        void Need(string key, int n) { if (InventoryHelper.Get(inv, key) < n) throw new InvalidOperationException($"{config.GetItemName(key)}不足×{n}"); }
        try
        {
            Need("xuantie", w.Forge.Xuantie);
            if (w.Forge.ShenlianShi > 0) Need("shenlian_shi", w.Forge.ShenlianShi);
            if (w.Forge.FabaoBenyuan > 0) Need("fabao_benyuan", w.Forge.FabaoBenyuan);
        }
        catch (InvalidOperationException ex) { return (false, ex.Message); }
        if (p.SpiritStones < w.Forge.SpiritStones) return (false, "灵石不足");
        var flagsPre = PlayerFlagsHelper.Load(p);
        var bonus = InventoryHelper.Get(inv, "shenlian_shi") > 0 && HasAny(inv, "wunianfu", "wunian_fu") ? 5 : 0;
        bonus += flagsPre.DivineForgeBonusPct;
        inv["xuantie"] = Math.Max(0, InventoryHelper.Get(inv, "xuantie") - w.Forge.Xuantie);
        if (w.Forge.ShenlianShi > 0) inv["shenlian_shi"] = Math.Max(0, InventoryHelper.Get(inv, "shenlian_shi") - w.Forge.ShenlianShi);
        p.SpiritStones -= w.Forge.SpiritStones;
        InventoryHelper.Save(p, inv);
        flagsPre.DivineForgeBonusPct = 0;
        PlayerFlagsHelper.Save(p, flagsPre);
        if (Random.Shared.Next(100) > 40 + bonus)
        {
            p.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            return (false, "锻造失败，材料已消耗（神炼石/无念符可提升成功率）");
        }
        var flags = PlayerFlagsHelper.Load(p);
        flags.DivineWeaponKey = w.Key;
        PlayerFlagsHelper.Save(p, flags);
        var data = EquipmentStateHelper.Load(p);
        var id = data.NextBagId++;
        data.Bag.Add(new EquipEntry
        {
            Id = id, Slot = "weapon", Name = w.Name, Grade = "神", Attack = w.Attack,
            Defense = w.Defense, Hp = w.Hp, Locked = true
        });
        data.Equipped["weapon"] = id;
        EquipmentStateHelper.Save(p, data);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"🌟锻造成功！【{w.Name}】{w.Desc}");
    }

    public async Task<(bool Ok, string Reply)> ExchangeXianYuAsync(string wxId, string mode, long amount, CancellationToken ct = default)
    {
        if (amount <= 0) return (false, "数量须大于0");
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var eco = config.Economy;
        return mode switch
        {
            "天晶" or "tianjing" => await Swap(p, amount, eco.CrystalPerTianJing, true,
                () => p.SpiritCrystals >= amount,
                () => { p.SpiritCrystals -= amount; p.BoundTianJing += amount; }),
            "仙玉" or "xianyu" => await Swap(p, amount, eco.TianJingPerXianYu, true,
                () => p.BoundTianJing >= amount,
                () => { p.BoundTianJing -= amount; p.TianJing += amount; }),
            "灵晶" or "crystal" => await Swap(p, amount, eco.SpiritStonePerCrystal, false,
                () => p.SpiritStones >= amount * eco.SpiritStonePerCrystal,
                () => { p.SpiritStones -= amount * eco.SpiritStonePerCrystal; p.SpiritCrystals += amount; }),
            _ => (false, "【兑换天晶#灵晶数】【兑换仙玉#天晶数】")
        };
    }

    private async Task<(bool Ok, string Reply)> Swap(
        PlayerEntity p, long amount, long rate, bool forward, Func<bool> check, Action apply)
    {
        if (!check()) return (false, "余额不足");
        apply();
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(CancellationToken.None);
        return (true, "💱兑换完成");
    }

    public Task<(bool Ok, string Reply)> UseHireTokenAsync(string wxId, CancellationToken ct = default) =>
        hire.UseHireTokenAsync(wxId, ct);

    public async Task<(bool Ok, string Reply)> UseConsumableAsync(string wxId, string itemKey, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var effectKey = EconomyItemKeys.Normalize(itemKey);
        if (!config.Economy.Effects.TryGetValue(effectKey, out var eff))
            return (false, "该物品不可直接使用");
        if (eff.Type is "divineRefine" or "treasureOrigin")
            return (false, "该物品为锻造材料，请在【锻造神兵#key】流程中使用");
        if (eff.Type == "breakBond" && string.IsNullOrEmpty(p.PartnerWxId))
            return (false, "当前无道侣，无需绝缘");
        if (eff.Type == "sectLeave" && p.SpiritStones < eff.PenaltySpiritStones)
            return (false, "灵石不足以叛出师门");
        if (eff.Type == "sectLeave" && p.GuildId is not null && p.GuildRole == "盟主")
            return (false, "盟主不可凭叛出师门令退出，请先转让仙盟");

        var inv = InventoryHelper.Parse(p.InventoryJson);
        if (!TryConsumeOne(inv, itemKey, out var consumedKey))
            return (false, $"缺少{config.GetItemName(itemKey)}");
        InventoryHelper.Save(p, inv);

        var flags = PlayerFlagsHelper.Load(p);
        string msg = eff.Desc;
        switch (eff.Type)
        {
            case "randomCrystal":
                var c = Random.Shared.Next(eff.Min, eff.Max + 1);
                p.SpiritCrystals += c;
                msg = $"获得灵晶×{c}";
                break;
            case "randomTianJing":
                var t = Random.Shared.Next(eff.Min, eff.Max + 1);
                p.BoundTianJing += t;
                msg = $"获得绑定天晶×{t}";
                break;
            case "hireMercenary":
                flags.HireMercenaryReady = true;
                msg = "雇佣散修已就绪，困难秘境或跑环可消耗助战";
                break;
            case "currencyBoost":
                var hours = eff.DurationHours > 0 ? eff.DurationHours : 24;
                flags.CurrencyBoostUntilUnix = DateTimeOffset.UtcNow.AddHours(hours).ToUnixTimeSeconds();
                flags.TreasureBonusSlots = eff.TreasureBonusSlots > 0 ? eff.TreasureBonusSlots : 0;
                msg = flags.TreasureBonusSlots > 0
                    ? $"通宝如意 {hours}h：灵石 +{eff.SpiritStoneBonusPct}%，法宝槽 +{flags.TreasureBonusSlots}"
                    : $"通宝如意 {hours}h：灵石收益 +{eff.SpiritStoneBonusPct}%";
                break;
            case "treasureChest":
                var loot = CurrencyBoostHelper.ApplySpiritStoneBonus(p, config, Random.Shared.Next(5000, 50000));
                p.SpiritStones += loot;
                msg = $"灵宝盲盒开出灵石{loot}";
                break;
            case "clearMind":
                p.RedName = Math.Max(0, p.RedName - 50);
                msg = "心魔消散，红名-50";
                break;
            case "breakBond":
                var mate = await db.Players.FirstOrDefaultAsync(x => x.WxId == p.PartnerWxId, ct);
                ClearPartnerBond(p);
                if (mate is not null) ClearPartnerBond(mate);
                msg = "绝缘令生效，已解除道侣关系";
                break;
            case "sectLeave":
                p.SpiritStones -= eff.PenaltySpiritStones;
                if (p.GuildId is not null)
                {
                    p.GuildId = null;
                    p.GuildRole = null;
                    msg = $"已叛出师门，扣除灵石×{eff.PenaltySpiritStones} 并退出仙盟";
                }
                else
                    msg = $"已使用叛出师门令，扣除灵石×{eff.PenaltySpiritStones}";
                break;
            default:
                return (false, $"未实现的物品效果：{eff.Type}");
        }
        PlayerFlagsHelper.Save(p, flags);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"✨{config.GetItemName(consumedKey)}：{msg}");
    }

    private static bool TryConsumeOne(Dictionary<string, int> inv, string itemKey, out string consumedKey)
    {
        foreach (var k in EconomyItemKeys.ConsumptionCandidates(itemKey))
        {
            if (InventoryHelper.Get(inv, k) < 1) continue;
            inv[k] = InventoryHelper.Get(inv, k) - 1;
            if (inv[k] <= 0) inv.Remove(k);
            consumedKey = k;
            return true;
        }
        consumedKey = itemKey;
        return false;
    }

    private static bool HasAny(Dictionary<string, int> inv, params string[] keys)
    {
        foreach (var k in keys)
            if (InventoryHelper.Get(inv, k) > 0) return true;
        return false;
    }

    private static void ClearPartnerBond(Infrastructure.Data.Entities.PlayerEntity p)
    {
        p.PartnerWxId = null;
        p.PartnerBondLevel = 1;
        p.PartnerBondExp = 0;
        p.PartnerSinceDate = null;
        p.PendingPartnerFromWxId = null;
    }

    public async Task<string> ShowEnemiesAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var flags = PlayerFlagsHelper.Load(p);
        if (flags.Enemies.Count == 0) return "=====仇敌榜=====\n暂无仇敌（被击败后会记录击杀者）";
        var lines = flags.Enemies.Select((e, i) => $"{i + 1}.【{e.Nick}】UID{e.Uid} 击杀你{e.KillCount}次");
        var bounty = flags.BountyTargetUid is { } uid ? $"\n当前追杀目标 UID{uid}" : "";
        return $"=====仇敌榜=====\n{string.Join("\n", lines)}{bounty}\n【追杀#UID】设目标并突袭";
    }

    public async Task<(bool Ok, string Reply)> SetBountyAsync(string wxId, long targetUid, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var target = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.Id == targetUid, ct);
        if (target is null) return (false, "目标不存在");
        var flags = PlayerFlagsHelper.Load(p);
        flags.BountyTargetUid = targetUid;
        PlayerFlagsHelper.Save(p, flags);
        await db.SaveChangesAsync(ct);
        return (true, $"🎯已锁定追杀【{target.NickName}】UID{targetUid}，同图发【突袭#UID】");
    }

    public async Task<(bool Ok, string Reply)> ChaseEnemyAsync(string wxId, long targetUid, CancellationToken ct = default)
    {
        await SetBountyAsync(wxId, targetUid, ct);
        return await combat.StartRaidFightAsync(wxId, targetUid, ct);
    }

    public async Task<string> ShowNameCardAsync(string wxId, long? targetUid, CancellationToken ct = default)
    {
        PlayerEntity? p;
        if (targetUid is { } uid)
            p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.Id == uid, ct);
        else
            p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var snap = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config);
        var flags = PlayerFlagsHelper.Load(p);
        var zodiac = flags.ZodiacOwned.Count == 0 ? "无" : string.Join("、", flags.ZodiacOwned);
        return $"""
            =====📇名片=====
            【{p.NickName}】UID{p.Id} Lv.{p.Level} {p.RealmName}
            战力{snap.CombatPower} 红名{p.RedName}
            仙盟{(p.GuildId is null ? "无" : p.GuildId.ToString())} 生肖{zodiac}
            道侣{(string.IsNullOrEmpty(p.PartnerWxId) ? "无" : "有")}
            """;
    }

    public Task<(bool Ok, string Reply)> PlayGomokuAsync(string wxId, string move, CancellationToken ct = default) =>
        gomoku.PlayAsync(wxId, move, ct);

    public Task<(bool Ok, string Reply)> SignInImageAsync(string wxId, CancellationToken ct = default) =>
        imageSignIn.SignInAsync(wxId, ct);
}
