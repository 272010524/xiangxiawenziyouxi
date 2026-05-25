using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Core.Cooldown;
using Xiuxian.Game.Abstractions.Pets;
using Xiuxian.Game.Content;
using Xiuxian.Infrastructure.Data;
using static Xiuxian.Game.Core.Pets.PetStateHelper;

namespace Xiuxian.Game.Core.Pets;

public sealed class PetService(XiuxianDbContext db, GameConfigStore config, ICooldownService cooldown) : IPetService
{
    public async Task<string> ShowPetsAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        var state = Load(p);
        if (state.Pets.Count == 0)
        {
            var opts = string.Join("\n", config.Pets.Templates.Select((t, i) => $"{i + 1}.【{t.Name}】"));
            return $"""
                =====🧙灵宠🧙=====
                尚无灵宠，昆仑山或新手可领取：
                {opts}
                【领取灵宠#编号】
                """;
        }
        var lines = state.Pets.Select((pet, i) =>
            $"{i + 1}.【{pet.Name}】T{pet.Tier} Lv.{pet.Level} 🗡{pet.Atk} 🛡{pet.Def} 🩸{pet.Hp}{(i == state.MainIndex ? " ★主宠" : "")}");
        return $"""
            =====🧙灵宠🧙=====
            {string.Join("\n", lines)}
            =================
            【切换灵宠#编号】【合成灵宠】同阶2只合一（升阶）
            """;
    }

    public async Task<(bool Ok, string Reply)> ClaimStarterPetAsync(string wxId, int templateIndex, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var state = Load(p);
        if (state.Pets.Count > 0) return (false, "已有灵宠");
        if (templateIndex < 1 || templateIndex > config.Pets.Templates.Count)
            return (false, "编号无效");
        var tpl = config.Pets.Templates[templateIndex - 1];
        state.Pets.Add(FromTemplate(tpl));
        state.MainIndex = 0;
        Save(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🐾获得灵宠【{tpl.Name}】！");
    }

    public async Task<(bool Ok, string Reply)> SetMainPetAsync(string wxId, int index, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var state = Load(p);
        if (index < 1 || index > state.Pets.Count) return (false, "灵宠编号无效");
        var (cdOk, cdErr) = cooldown.TryUse(p, "petSwitch", config.Cooldowns.PetSwitchSeconds);
        if (!cdOk) return (false, cdErr ?? "切换灵宠冷却中");
        state.MainIndex = index - 1;
        Save(p, state);
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"★主宠切换为【{state.Pets[state.MainIndex].Name}】");
    }

    public async Task<(bool Ok, string Reply)> MergePetsAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var state = Load(p);
        var tier = state.Pets.GroupBy(x => x.Tier).FirstOrDefault(g => g.Count() >= config.Pets.MergeSameTierCost);
        if (tier is null) return (false, $"需要同阶灵宠×{config.Pets.MergeSameTierCost}才能合成");
        var toRemove = state.Pets.Where(x => x.Tier == tier.Key).Take(config.Pets.MergeSameTierCost).ToList();
        foreach (var r in toRemove) state.Pets.Remove(r);
        var basePet = toRemove[0];
        var nextTpl = config.Pets.Templates.FirstOrDefault(t => t.Tier == basePet.Tier + 1)
            ?? config.Pets.Templates.Last();
        var merged = FromTemplate(nextTpl);
        merged.Level = basePet.Level + 1;
        state.Pets.Add(merged);
        if (state.MainIndex >= state.Pets.Count) state.MainIndex = state.Pets.Count - 1;
        Save(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🔮合成成功！【{merged.Name}】T{merged.Tier}");
    }
}
