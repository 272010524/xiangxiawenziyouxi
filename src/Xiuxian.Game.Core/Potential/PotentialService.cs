using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Potential;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Content;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Potential;

public sealed class PotentialService(XiuxianDbContext db, GameConfigStore config) : IPotentialService
{
    public async Task<string> ShowPotentialAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        var allocated = p.PotConstitution + p.PotStrength + p.PotEndurance + p.PotAgility;
        return $"""
            =====🧙潜能🧙=====
            剩余潜能点数：{p.UnallocatedPotential}
            已分配潜能点数：{allocated}
            潜能洗点次数：{p.PotentialResets}次
            🧘体质：{p.PotConstitution}
            💪力量：{p.PotStrength}
            🛡耐力：{p.PotEndurance}
            🏃敏捷：{p.PotAgility}
            ===============
            【分配体质#数值】【分配力量#数值】
            【分配耐力#数值】【分配敏捷#数值】
            【潜能详解】【潜能洗点】
            """;
    }

    public Task<string> ShowPotentialHelpAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult("""
            =====潜能详解=====
            体质→生命、暴击、韧性
            力量→攻击、命中、暴击
            耐力→防御、闪避、韧性
            敏捷→攻击、防御、闪避
            升级每次+2未分配潜能
            ===============
            """);

    public async Task<(bool Ok, string Reply)> AllocateAsync(string wxId, string stat, int amount, CancellationToken cancellationToken = default)
    {
        if (amount <= 0) return (false, "分配数量须大于0");
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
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
        var snap = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level));
        return (true, $"✅已分配{stat}+{amount}，剩余潜能{p.UnallocatedPotential}，战力{snap.CombatPower}");
    }

    public async Task<(bool Ok, string Reply)> RespecAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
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
