using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Potential;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Zhengfa;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Potential;

public sealed class PotentialService(XiuxianDbContext db, GameConfigStore config) : IPotentialService
{
    public async Task<string> ShowPotentialAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var allocated = p.PotConstitution + p.PotStrength + p.PotEndurance + p.PotAgility;
        var full = AttributeCalculator.CalcCombatStats(p, config);
        var pot = AttributeCalculator.CalcPotentialOnlyStats(p);
        return $"""
            =====🧙潜能🧙=====
            剩余潜能点数：{p.UnallocatedPotential}
            已分配潜能点数：{allocated}
            潜能洗点次数：{p.PotentialResets}次
            体质：{p.PotConstitution}+{Math.Max(0, full.Hp - pot.Hp)}
            力量：{p.PotStrength}+{Math.Max(0, full.Atk - pot.Atk)}
            耐力：{p.PotEndurance}+{Math.Max(0, full.Def - pot.Def)}
            敏捷：{p.PotAgility}+{Math.Max(0, full.Hit + full.Dodge - pot.Hit - pot.Dodge)}

            属性增加：
            生命：{pot.Hp}+{Math.Max(0, full.Hp - pot.Hp)}
            攻击：{pot.Atk}+{Math.Max(0, full.Atk - pot.Atk)}
            防御：{pot.Def}+{Math.Max(0, full.Def - pot.Def)}
            命中：{pot.Hit}+{Math.Max(0, full.Hit - pot.Hit)}
            闪避：{pot.Dodge}+{Math.Max(0, full.Dodge - pot.Dodge)}
            暴击：{pot.Crit}+{Math.Max(0, full.Crit - pot.Crit)}
            韧性：{pot.Res}+{Math.Max(0, full.Res - pot.Res)}
            ===============
            【分配力量/体质#数值】增加对应潜能，如【分配力量#1】
            【潜能详解】查看各潜能增加的属性
            【潜能洗点】重新分配潜能点
            """;
    }

    public Task<string> ShowPotentialHelpAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult("""
            =====🧙潜能详解🧙=====
            体质介绍：
            每点体质=8点生命
            特殊属性=1点暴击、1点韧性
            力量介绍：
            每点力量=2点生命、3点攻击
            特殊属性=1点暴击、1点命中
            耐力介绍：
            每点耐力=2点生命、3点防御
            特殊属性=1点韧性、1点闪避
            敏捷介绍：
            每点敏捷=4点生命、1点攻击、1点防御
            特殊属性=1点命中、1点闪避

            发送【新手攻略】查看每种属性说明
            """);

    public async Task<(bool Ok, string Reply)> AllocateAsync(string wxId, string stat, int amount, CancellationToken cancellationToken = default)
    {
        if (amount <= 0) return (false, "分配数量须大于0");
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (p.UnallocatedPotential < amount)
            return (false, $"潜能不足，剩余{p.UnallocatedPotential}点");
        switch (stat)
        {
            case "体质": p.PotConstitution += amount; break;
            case "力量": p.PotStrength += amount; break;
            case "耐力": p.PotEndurance += amount; break;
            case "敏捷": p.PotAgility += amount; break;
            default: return (false, "未知属性，支持：体质/力量/耐力/敏捷");
        }
        p.UnallocatedPotential -= amount;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🆗分配成功,可以发送【潜能】查看");
    }

    public async Task<(bool Ok, string Reply)> RespecAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (p.PotentialResets <= 0) return (false, "潜能洗点次数不足");
        var back = p.PotConstitution + p.PotStrength + p.PotEndurance + p.PotAgility;
        p.UnallocatedPotential += back;
        p.PotConstitution = p.PotStrength = p.PotEndurance = p.PotAgility = 0;
        p.PotentialResets--;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🔄潜能已重置，未分配潜能{p.UnallocatedPotential}，剩余洗点次数{p.PotentialResets}");
    }
}
