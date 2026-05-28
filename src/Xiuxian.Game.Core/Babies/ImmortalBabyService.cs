using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Babies;
using Xiuxian.Game.Core.Equipment;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Babies;

public sealed class ImmortalBabyService(XiuxianDbContext db) : IImmortalBabyService
{
    public async Task<string> ShowAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return "请先【注册】。";
        var (baby, mate) = await LoadBabyAsync(p, ct);
        if (baby is null || !baby.Active)
            return $"""
                @{DisplayName(p)}
                ====🧙仙宝🧙====
                🧸仙宝：无
                💒仙宝等级：1级[0/50]
                📊天伦等级：1级[0/50]
                ---------------------
                💒仙宝加成:
                🩸生命：0
                🗡攻击：0
                🛡防御：0
                ---------------------
                📊天伦六维加成:
                🎯命中：0
                💨闪避：0
                💢暴击：0
                🪙韧性：0
                🧿灵力：0
                🔮魂力：0
                ================
                【孕育仙宝#名字#性别】耗费2000绑定天晶💎。
                【仙宝改名#名字】耗费200绑定天晶💎。
                【培育仙宝#灵晶数目💰】1灵晶1点经验。
                【天伦之乐#绑定天晶数目💎】1绑定天晶1点经验，三人共享。
                """;

        var (hp, atk, def) = ImmortalBabyMath.ParentBonus(baby);
        var family = ImmortalBabyMath.FamilyBonus(baby);
        return $"""
            @{DisplayName(p)}
            ====🧙仙宝🧙====
            🧸仙宝：{baby.Name}
            💒仙宝等级：{baby.Level}级[{baby.Exp}/{ImmortalBabyMath.Need(baby.Level)}]
            [蛋糕]生日：{BornText(baby)}
            [蛋糕]年龄：{AgeDays(baby):0.0}天
            📊天伦等级：{baby.FamilyLevel}级[{baby.FamilyExp}/{ImmortalBabyMath.FamilyNeed(baby.FamilyLevel)}]
            ---------------------
            💒仙宝加成:
            🩸生命：{hp}
            🗡攻击：{atk}
            🛡防御：{def}
            ---------------------
            📊天伦六维加成:
            🎯命中：{family.Hit}
            💨闪避：{family.Dodge}
            💢暴击：{family.Crit}
            🪙韧性：{family.Res}
            🧿灵力：{family.Spirit}
            🔮魂力：{family.Soul}
            ================
            【仙宝属性】【仙宝装备】【仙宝潜能】【仙宝组队】
            """;
    }

    public async Task<string> ShowAttributesAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return "请先【注册】。";
        var (baby, mate) = await LoadBabyAsync(p, ct);
        if (baby is null || !baby.Active) return "🧸仙宝：无";
        var father = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == baby.FatherWxId, ct);
        var mother = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == baby.MotherWxId, ct);
        var stats = ImmortalBabyMath.Stats(baby, p);
        return $"""
            @{DisplayName(p)}
            =====🧸仙宝属性🧸=====
            🧸昵称：{baby.Name}
            🧸性别：{baby.Gender}
            👨🏻‍🦰父亲：{DisplayName(father)}
            👩🏻母亲：{DisplayName(mother)}
            🌈境界：{BabyRealm(baby.Level)} Lv.{baby.Level}
            👏战斗力：{stats.Power}
            🔱灵根：{(baby.Gender.Contains('男') ? "阳灵根" : "阴灵根")}
            💪体质：{(baby.Level >= 200 ? "荒古圣体" : "先天道胎")}
            🌀领域：{(baby.Level >= 300 ? "六道轮回2级" : baby.Level >= 200 ? "六道轮回1级" : "未觉醒")}
            🩸生命：{stats.Hp}/{stats.Hp}
            🗡攻击：{stats.Atk}
            🛡防御：{stats.Def}
            🎯命中：{stats.Hit}
            💨闪避：{stats.Dodge}
            💢暴击：{stats.Crit}
            🪙韧性：{stats.Res}
            🧿灵力：{stats.Spirit}
            🔮魂力：{stats.Soul}
            """;
    }

    public async Task<string> ShowEquipmentAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return "请先【注册】。";
        var (baby, _) = await LoadBabyAsync(p, ct);
        if (baby is null || !baby.Active) return "🧸仙宝：无";
        var lines = new List<string>();
        foreach (var slot in EquipmentStateHelper.SlotCn.Keys)
        {
            var name = EquipmentStateHelper.SlotCn[slot];
            var emoji = EquipmentStateHelper.SlotEmoji.GetValueOrDefault(slot, "");
            if (!baby.Equipment.TryGetValue(slot, out var eqRef))
            {
                lines.Add($"{emoji}{name}:无");
                lines.Add("---------------");
                continue;
            }

            var owner = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == eqRef.OwnerWxId, ct);
            var data = owner is null ? null : EquipmentStateHelper.Load(owner);
            var eq = data?.Bag.FirstOrDefault(x => x.Id == eqRef.EquipmentId);
            lines.Add(eq is null
                ? $"{emoji}{name}:装备已失效\n---------------"
                : $"""
                    {emoji}{name}:{eq.Name}🔒
                    🌟评分:{eq.Grade} 💧洗练:{eq.WashCount}
                    🩸生命:{eq.Hp} 🗡攻击:{eq.Attack} 🛡防御:{eq.Defense}
                    👤归属:{DisplayName(owner)}
                    ---------------
                    """);
        }

        return $"""
            =====🧸仙宝装备🧸=====
            {string.Join("\n", lines)}
            ====================
            【仙宝装备#自身装备背包编号】
            【取下仙宝装备#仙宝装备位置】
            """;
    }

    public async Task<string> ShowPotentialAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return "请先【注册】。";
        var (baby, _) = await LoadBabyAsync(p, ct);
        if (baby is null || !baby.Active) return "🧸仙宝：无";
        var allocated = baby.PotConstitution + baby.PotStrength + baby.PotEndurance + baby.PotAgility;
        var stats = ImmortalBabyMath.Stats(baby);
        return $"""
            =====🧙仙宝潜能🧙=====
            剩余潜能点数：{baby.Potential}
            已分配潜能点数：{allocated}
            潜能洗点次数：{baby.ResetCount}次
            体质：{baby.PotConstitution}
            力量：{baby.PotStrength}
            耐力：{baby.PotEndurance}
            敏捷：{baby.PotAgility}

            属性增加：
            生命：{stats.Hp}
            攻击：{stats.Atk}
            防御：{stats.Def}
            命中：{stats.Hit}
            闪避：{stats.Dodge}
            暴击：{stats.Crit}
            韧性：{stats.Res}
            ===============
            【分配仙宝力量/体质/耐力/敏捷#数值】增加对应潜能
            【仙宝潜能洗点】重新分配潜能点
            """;
    }

    public async Task<(bool Ok, string Reply)> BirthAsync(string wxId, string name, string gender, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, "请先【注册】。");
        if (string.IsNullOrWhiteSpace(p.PartnerWxId)) return (false, "没有道侣，无法孕育仙宝。");
        var mate = await db.Players.FirstOrDefaultAsync(x => x.WxId == p.PartnerWxId, ct);
        if (mate is null) return (false, "道侣数据异常。");
        var existing = PlayerFlagsHelper.Load(p).ImmortalBaby;
        if (existing?.Active == true) return (false, $"已有仙宝【{existing.Name}】。");
        if (p.BoundTianJing < 2000) return (false, "绑定天晶不足，需要2000。");

        p.BoundTianJing -= 2000;
        var (father, mother) = ResolveParents(p, mate);
        var baby = new ImmortalBabyState
        {
            Active = true,
            Name = CleanName(name),
            Gender = string.IsNullOrWhiteSpace(gender) ? "未知" : gender.Trim(),
            FatherWxId = father.WxId,
            MotherWxId = mother.WxId,
            BornAt = DateTimeOffset.UtcNow.ToString("O"),
            Potential = 0
        };
        SaveBaby(p, baby);
        SaveBaby(mate, baby);
        await db.SaveChangesAsync(ct);
        return (true, $"🧸仙宝【{baby.Name}】孕育成功，可发送【仙宝】查看。");
    }

    public async Task<(bool Ok, string Reply)> RenameAsync(string wxId, string name, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, "请先【注册】。");
        var mate = await FindMateAsync(p, ct);
        var baby = PlayerFlagsHelper.Load(p).ImmortalBaby;
        if (baby?.Active != true) return (false, "🧸仙宝：无");
        if (p.BoundTianJing < 200) return (false, "绑定天晶不足，需要200。");
        p.BoundTianJing -= 200;
        baby.Name = CleanName(name);
        SaveBaby(p, baby);
        if (mate is not null) SaveBaby(mate, baby);
        await db.SaveChangesAsync(ct);
        return (true, $"🧸仙宝已改名为【{baby.Name}】。");
    }

    public async Task<(bool Ok, string Reply)> TrainAsync(string wxId, int spiritCrystals, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, "请先【注册】。");
        if (spiritCrystals <= 0) return (false, "数量必须大于0。");
        if (p.SpiritCrystals < spiritCrystals) return (false, "灵晶不足。");
        var mate = await FindMateAsync(p, ct);
        var baby = PlayerFlagsHelper.Load(p).ImmortalBaby;
        if (baby?.Active != true) return (false, "🧸仙宝：无");
        p.SpiritCrystals -= spiritCrystals;
        var up = AddBabyExp(baby, spiritCrystals);
        SaveBaby(p, baby);
        if (mate is not null) SaveBaby(mate, baby);
        await db.SaveChangesAsync(ct);
        return (true, $"🧸培育成功，仙宝经验+{spiritCrystals}，当前{baby.Level}级[{baby.Exp}/{ImmortalBabyMath.Need(baby.Level)}]，升级{up}次。");
    }

    public async Task<(bool Ok, string Reply)> FamilyJoyAsync(string wxId, int boundTianJing, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, "请先【注册】。");
        if (boundTianJing <= 0) return (false, "数量必须大于0。");
        if (p.BoundTianJing < boundTianJing) return (false, "绑定天晶不足。");
        var mate = await FindMateAsync(p, ct);
        var baby = PlayerFlagsHelper.Load(p).ImmortalBaby;
        if (baby?.Active != true) return (false, "🧸仙宝：无");
        p.BoundTianJing -= boundTianJing;
        var up = AddFamilyExp(baby, boundTianJing);
        SaveBaby(p, baby);
        if (mate is not null) SaveBaby(mate, baby);
        await db.SaveChangesAsync(ct);
        return (true, $"📊天伦之乐成功，天伦经验+{boundTianJing}，当前{baby.FamilyLevel}级[{baby.FamilyExp}/{ImmortalBabyMath.FamilyNeed(baby.FamilyLevel)}]，升级{up}次。");
    }

    public async Task<(bool Ok, string Reply)> AllocatePotentialAsync(string wxId, string stat, int points, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, "请先【注册】。");
        var mate = await FindMateAsync(p, ct);
        var baby = PlayerFlagsHelper.Load(p).ImmortalBaby;
        if (baby?.Active != true) return (false, "🧸仙宝：无");
        if (points <= 0) return (false, "点数必须大于0。");
        if (baby.Potential < points) return (false, $"仙宝潜能不足，剩余{baby.Potential}点。");
        switch (stat)
        {
            case "体质": baby.PotConstitution += points; break;
            case "力量": baby.PotStrength += points; break;
            case "耐力": baby.PotEndurance += points; break;
            case "敏捷": baby.PotAgility += points; break;
            default: return (false, "可分配：体质、力量、耐力、敏捷。");
        }
        baby.Potential -= points;
        SaveBaby(p, baby);
        if (mate is not null) SaveBaby(mate, baby);
        await db.SaveChangesAsync(ct);
        return (true, $"🆗仙宝{stat}+{points}，剩余潜能{baby.Potential}。");
    }

    public async Task<(bool Ok, string Reply)> ResetPotentialAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, "请先【注册】。");
        var mate = await FindMateAsync(p, ct);
        var baby = PlayerFlagsHelper.Load(p).ImmortalBaby;
        if (baby?.Active != true) return (false, "🧸仙宝：无");
        if (baby.ResetCount <= 0) return (false, "仙宝潜能洗点次数不足。");
        var back = baby.PotConstitution + baby.PotStrength + baby.PotEndurance + baby.PotAgility;
        baby.Potential += back;
        baby.PotConstitution = baby.PotStrength = baby.PotEndurance = baby.PotAgility = 0;
        baby.ResetCount--;
        SaveBaby(p, baby);
        if (mate is not null) SaveBaby(mate, baby);
        await db.SaveChangesAsync(ct);
        return (true, $"🔄仙宝潜能已重置，未分配潜能{baby.Potential}，剩余洗点次数{baby.ResetCount}。");
    }

    public async Task<(bool Ok, string Reply)> EquipAsync(string wxId, int bagIndexOrId, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, "请先【注册】。");
        var mate = await FindMateAsync(p, ct);
        var baby = PlayerFlagsHelper.Load(p).ImmortalBaby;
        if (baby?.Active != true) return (false, "🧸仙宝：无");
        var data = EquipmentStateHelper.Load(p);
        var eq = data.Bag.FirstOrDefault(x => x.Id == bagIndexOrId) ?? data.Bag.ElementAtOrDefault(bagIndexOrId - 1);
        if (eq is null) return (false, "装备不存在。");
        if (ImmortalBabyMath.IsEquipmentUsedByBaby(p, eq.Id)) return (false, "该装备已在仙宝身上。");
        baby.Equipment[eq.Slot] = new BabyEquipmentRef { OwnerWxId = wxId, EquipmentId = eq.Id };
        SaveBaby(p, baby);
        if (mate is not null) SaveBaby(mate, baby);
        await db.SaveChangesAsync(ct);
        return (true, $"🧸仙宝已装备【{eq.Name}】，该装备只能由赠装者取下。");
    }

    public async Task<(bool Ok, string Reply)> UnequipAsync(string wxId, string slot, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, "请先【注册】。");
        var mate = await FindMateAsync(p, ct);
        var baby = PlayerFlagsHelper.Load(p).ImmortalBaby;
        if (baby?.Active != true) return (false, "🧸仙宝：无");
        var slotKey = ParseSlot(slot);
        if (slotKey.Length == 0) return (false, "装备位置错误。");
        if (!baby.Equipment.TryGetValue(slotKey, out var eqRef)) return (false, "该位置没有仙宝装备。");
        if (eqRef.OwnerWxId != wxId) return (false, "只能由赠装者取下该仙宝装备。");
        baby.Equipment.Remove(slotKey);
        SaveBaby(p, baby);
        if (mate is not null) SaveBaby(mate, baby);
        await db.SaveChangesAsync(ct);
        return (true, "已取下仙宝装备。");
    }

    public async Task<(bool Ok, string Reply)> JoinPartyAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, "请先【注册】。");
        var baby = PlayerFlagsHelper.Load(p).ImmortalBaby;
        if (baby?.Active != true) return (false, "🧸仙宝：无");
        var power = ImmortalBabyMath.Stats(baby, p).Power;
        if (power < ImmortalBabyMath.PartyPowerRequired)
            return (false, $"🧸仙宝【{baby.Name}】战力未达到10W无法组队。");
        if (p.PartyId is null) return (false, "请先【创建队伍】。");
        var party = await db.Parties.FirstOrDefaultAsync(x => x.Id == p.PartyId, ct);
        if (party is null) return (false, "队伍不存在。");
        var members = Team.TeamHelper.ParseMembers(party);
        var marker = BabyMarker(wxId);
        if (!members.Contains(marker)) members.Add(marker);
        Team.TeamHelper.SaveMembers(party, members);
        await db.SaveChangesAsync(ct);
        return (true, $"🧸仙宝【{baby.Name}】已经加入队伍。");
    }

    private static int AddBabyExp(ImmortalBabyState baby, int exp)
    {
        baby.Exp += exp;
        var up = 0;
        while (baby.Level < ImmortalBabyMath.MaxLevel && baby.Exp >= ImmortalBabyMath.Need(baby.Level))
        {
            baby.Exp -= ImmortalBabyMath.Need(baby.Level);
            baby.Level++;
            baby.Potential += 8;
            up++;
        }
        return up;
    }

    private static int AddFamilyExp(ImmortalBabyState baby, int exp)
    {
        baby.FamilyExp += exp;
        var up = 0;
        while (baby.FamilyLevel < ImmortalBabyMath.MaxLevel && baby.FamilyExp >= ImmortalBabyMath.FamilyNeed(baby.FamilyLevel))
        {
            baby.FamilyExp -= ImmortalBabyMath.FamilyNeed(baby.FamilyLevel);
            baby.FamilyLevel++;
            up++;
        }
        return up;
    }

    private async Task<(ImmortalBabyState? Baby, PlayerEntity? Mate)> LoadBabyAsync(PlayerEntity p, CancellationToken ct)
    {
        var baby = PlayerFlagsHelper.Load(p).ImmortalBaby;
        var mate = await FindMateAsync(p, ct);
        if (baby?.Active != true && mate is not null)
            baby = PlayerFlagsHelper.Load(mate).ImmortalBaby;
        return (baby, mate);
    }

    private async Task<PlayerEntity?> FindMateAsync(PlayerEntity p, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(p.PartnerWxId)) return null;
        return await db.Players.FirstOrDefaultAsync(x => x.WxId == p.PartnerWxId, ct);
    }

    private static void SaveBaby(PlayerEntity p, ImmortalBabyState baby)
    {
        var flags = PlayerFlagsHelper.Load(p);
        flags.ImmortalBaby = baby;
        PlayerFlagsHelper.Save(p, flags);
        p.UpdatedAt = DateTimeOffset.UtcNow;
    }

    private static (PlayerEntity Father, PlayerEntity Mother) ResolveParents(PlayerEntity p, PlayerEntity mate)
    {
        var pGender = PlayerFlagsHelper.Load(p).Gender;
        var mGender = PlayerFlagsHelper.Load(mate).Gender;
        if (pGender.Contains("女") || mGender.Contains("男")) return (mate, p);
        return (p, mate);
    }

    private static string BabyMarker(string wxId) => $"baby:{wxId}";

    private static string CleanName(string name)
    {
        var n = string.IsNullOrWhiteSpace(name) ? "仙宝" : name.Trim();
        return n.Length > 12 ? n[..12] : n;
    }

    private static string ParseSlot(string value)
    {
        var v = value.Trim().ToLowerInvariant();
        return v switch
        {
            "武器" or "weapon" => "weapon",
            "帽子" or "hat" => "hat",
            "衣服" or "clothes" => "clothes",
            "手镯" or "bracelet" => "bracelet",
            "腰带" or "belt" => "belt",
            "鞋子" or "shoes" => "shoes",
            _ => ""
        };
    }

    private static string BabyRealm(int level) => level switch
    {
        >= 300 => "仙帝境",
        >= 200 => "天尊境",
        >= 120 => "渡劫境",
        >= 80 => "合体境",
        >= 40 => "元婴境",
        _ => "炼气境"
    };

    private static string BornText(ImmortalBabyState baby) =>
        DateTimeOffset.TryParse(baby.BornAt, out var born)
            ? born.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss")
            : "未知";

    private static double AgeDays(ImmortalBabyState baby) =>
        DateTimeOffset.TryParse(baby.BornAt, out var born)
            ? Math.Max(0, (DateTimeOffset.UtcNow - born).TotalDays)
            : 0;

    private static string DisplayName(PlayerEntity? p) =>
        p?.NickName ?? p?.Id.ToString() ?? "无";
}
