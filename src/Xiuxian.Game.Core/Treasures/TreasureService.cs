using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Treasures;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using static Xiuxian.Game.Core.Treasures.TreasureStateHelper;

namespace Xiuxian.Game.Core.Treasures;

public sealed class TreasureService(XiuxianDbContext db, GameConfigStore config) : ITreasureService
{
    public async Task<string> ShowTreasuresAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        EnsureStarter(p);
        await db.SaveChangesAsync(cancellationToken);
        var state = Load(p);
        var lines = new List<string>();
        var maxSlots = TreasureSlotHelper.GetMaxSlots(p, config);
        for (var i = 0; i < maxSlots; i++)
        {
            var label = FormatSlot(state, i);
            lines.Add($"🪄法宝{i + 1}：{label}");
            lines.Add("------------------");
        }
        return $"""
            =====🧙法宝🧙=====
            {string.Join("\n", lines)}
            =================
            【法宝背包】【装备法宝#槽位#背包序号】
            【法宝升级#槽位】【本命法宝#槽位】
            【法宝介绍】凡→神兵，本命+50%属性
            （通宝如意诀可临时 +1 槽，见【使用物品#tongbao_ruyi】）
            """;
    }

    public async Task<string> ShowBagAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        var state = Load(p);
        if (state.Bag.Count == 0) return "法宝背包为空，通关镇倭塔或昆仑山兑换可获得。";
        var lines = state.Bag.Select((t, i) =>
            $"{i}.【{t.Name}】{t.Tier} Lv.{t.Level} 🩸{t.Hp} 🗡{t.Atk} 🛡{t.Def}{(t.Benming ? " 本命" : "")}");
        return $"=====法宝背包=====\n{string.Join("\n", lines)}\n【装备法宝#槽位#序号】";
    }

    public async Task<(bool Ok, string Reply)> EquipAsync(string wxId, int slot, int bagIndex, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var maxSlots = TreasureSlotHelper.GetMaxSlots(p, config);
        if (slot < 1 || slot > maxSlots) return (false, $"槽位1-{maxSlots}");
        var state = Load(p);
        if (bagIndex < 0 || bagIndex >= state.Bag.Count) return (false, "背包序号无效");
        while (state.Slots.Count < maxSlots)
            state.Slots.Add(-1);
        state.Slots[slot - 1] = bagIndex;
        Save(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        var t = state.Bag[bagIndex];
        return (true, $"✅已装备【{t.Name}】到槽位{slot}");
    }

    public async Task<(bool Ok, string Reply)> UpgradeAsync(string wxId, int slot, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var state = Load(p);
        var t = GetEquipped(state, slot);
        if (t is null) return (false, "该槽位未装备法宝");
        if (t.Level >= config.Treasures.MaxLevel) return (false, "已达最高等级");
        var cost = config.Treasures.UpgradeCrystalPerLevel * t.Level;
        if (p.SpiritCrystals < cost) return (false, $"需要{cost}灵晶");
        p.SpiritCrystals -= cost;
        t.Level++;
        t.Hp = (int)(t.Hp * 1.05);
        t.Atk = (int)(t.Atk * 1.05);
        t.Def = (int)(t.Def * 1.05);
        Save(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"⬆【{t.Name}】升至 Lv.{t.Level}（- {cost}灵晶）");
    }

    public async Task<(bool Ok, string Reply)> SetBenmingAsync(string wxId, int slot, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var state = Load(p);
        var t = GetEquipped(state, slot);
        if (t is null) return (false, "该槽位未装备法宝");
        if (t.Benming) return (false, "已是本命法宝");
        var cost = config.Treasures.BenmingBoundTianJing;
        if (p.BoundTianJing < cost) return (false, $"需要绑定天晶×{cost}");
        foreach (var item in state.Bag) item.Benming = false;
        t.Benming = true;
        p.BoundTianJing -= cost;
        Save(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🌟【{t.Name}】缔结本命，全属性+50%");
    }

    private static TreasureInstance? GetEquipped(TreasureState state, int slot)
    {
        if (slot < 1 || slot > state.Slots.Count) return null;
        var idx = state.Slots[slot - 1];
        if (idx < 0 || idx >= state.Bag.Count) return null;
        return state.Bag[idx];
    }

    private static string FormatSlot(TreasureState state, int slotIndex)
    {
        if (slotIndex >= state.Slots.Count) return "未装备";
        var idx = state.Slots[slotIndex];
        if (idx < 0 || idx >= state.Bag.Count) return "未装备";
        var t = state.Bag[idx];
        return $"{t.Name} Lv.{t.Level}（{t.Tier}）{(t.Benming ? "本命" : "")}";
    }

    private void EnsureStarter(Infrastructure.Data.Entities.PlayerEntity p)
    {
        var state = Load(p);
        if (state.Bag.Count > 0) return;
        var tpl = config.Treasures.Templates.FirstOrDefault();
        if (tpl is null) return;
        state.Bag.Add(CreateFromTemplate(tpl));
        state.Slots[0] = 0;
        Save(p, state);
    }
}
