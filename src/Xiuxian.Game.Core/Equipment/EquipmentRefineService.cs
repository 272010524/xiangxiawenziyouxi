using System.Text.Json;
using Xiuxian.Game.Abstractions.Equipment;
using Xiuxian.Game.Content;
using Xiuxian.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Xiuxian.Game.Core.Equipment;

public sealed class EquipmentRefineService(XiuxianDbContext db, GameConfigStore config) : IEquipmentRefineService
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public async Task<(bool Ok, string Reply)> RefineWeaponAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, "请先【注册】");
        if (string.IsNullOrEmpty(p.EquippedWeaponJson)) return (false, "未装备武器");
        if (p.SpiritStones < config.EquipmentRefine.RefineStoneCost) return (false, $"需要灵石×{config.EquipmentRefine.RefineStoneCost}");
        if (p.SpiritCrystals < config.EquipmentRefine.RefineCrystalCost) return (false, $"需要灵晶×{config.EquipmentRefine.RefineCrystalCost}");
        p.SpiritStones -= config.EquipmentRefine.RefineStoneCost;
        p.SpiritCrystals -= config.EquipmentRefine.RefineCrystalCost;
        var eq = JsonSerializer.Deserialize<EquipDto>(p.EquippedWeaponJson, JsonOpts) ?? new EquipDto();
        eq.Attack = Math.Max(1, eq.Attack + Random.Shared.Next(1, 6));
        eq.AffixLevel = eq.AffixLevel;
        p.EquippedWeaponJson = JsonSerializer.Serialize(eq, JsonOpts);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"⚔洗练完成！武器攻击→{eq.Attack}");
    }

    public async Task<(bool Ok, string Reply)> AffixArmorAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, "请先【注册】");
        if (string.IsNullOrEmpty(p.EquippedArmorJson)) return (false, "未装备防具");
        var eq = JsonSerializer.Deserialize<EquipDto>(p.EquippedArmorJson, JsonOpts) ?? new EquipDto();
        if (eq.AffixLevel >= config.EquipmentRefine.MaxAffixLevel) return (false, "附灵已满级");
        if (p.SpiritStones < config.EquipmentRefine.AffixStoneCost) return (false, $"需要灵石×{config.EquipmentRefine.AffixStoneCost}");
        if (p.SpiritCrystals < config.EquipmentRefine.AffixCrystalCost) return (false, $"需要灵晶×{config.EquipmentRefine.AffixCrystalCost}");
        p.SpiritStones -= config.EquipmentRefine.AffixStoneCost;
        p.SpiritCrystals -= config.EquipmentRefine.AffixCrystalCost;
        eq.AffixLevel++;
        eq.Defense = eq.Defense + eq.Defense * config.EquipmentRefine.AffixStatPercentPerLevel / 100;
        p.EquippedArmorJson = JsonSerializer.Serialize(eq, JsonOpts);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"🛡附灵 Lv.{eq.AffixLevel} 防御→{eq.Defense}");
    }

    private sealed class EquipDto
    {
        public int Attack { get; set; }
        public int Defense { get; set; }
        public int AffixLevel { get; set; }
    }
}
