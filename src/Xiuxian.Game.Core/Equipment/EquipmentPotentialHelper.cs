using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Equipment;

/// <summary>装备「全潜能」affix 与玩家潜能池联动：穿上加可分配点，取下扣回已分配点。</summary>
public static class EquipmentPotentialHelper
{
    public static int SumAllPotentialGrant(EquipEntry entry) =>
        entry.Affixes.Where(a => a.Key == EquipmentAffixCatalog.AllPotential).Sum(a => a.Value);

    public static void OnEquip(PlayerEntity p, EquipEntry entry)
    {
        var grant = SumAllPotentialGrant(entry);
        if (grant <= 0) return;
        p.UnallocatedPotential += grant;
    }

    public static void OnUnequip(PlayerEntity p, EquipEntry entry)
    {
        var grant = SumAllPotentialGrant(entry);
        if (grant <= 0) return;
        RemovePotentialGrant(p, grant);
    }

    public static void RemovePotentialGrant(PlayerEntity p, int grant)
    {
        if (grant <= 0) return;
        var remaining = grant;
        if (p.UnallocatedPotential >= remaining)
        {
            p.UnallocatedPotential -= remaining;
            return;
        }
        remaining -= p.UnallocatedPotential;
        p.UnallocatedPotential = 0;
        remaining = TakeFrom(remaining, () => p.PotConstitution, x => p.PotConstitution = x);
        remaining = TakeFrom(remaining, () => p.PotStrength, x => p.PotStrength = x);
        remaining = TakeFrom(remaining, () => p.PotEndurance, x => p.PotEndurance = x);
        TakeFrom(remaining, () => p.PotAgility, x => p.PotAgility = x);
    }

    private static int TakeFrom(int remaining, Func<int> get, Action<int> set)
    {
        if (remaining <= 0) return 0;
        var cur = get();
        var take = Math.Min(cur, remaining);
        set(cur - take);
        return remaining - take;
    }
}

public static class EquipmentSetReforgeHelper
{
    private static readonly string[] GradeOrder = ["E", "D", "C", "B", "A", "S", "SS", "SSS", "EX"];

    public static (bool Ok, string? Error) ValidateTarget(
        EquipEntry entry, ZhengfaEquipmentData data, EquipmentSetReforgeRulesConfigFile rules)
    {
        if (rules.RequireEquipped && !data.Equipped.ContainsValue(entry.Id))
            return (false, "仅已穿戴的套装仙器可重铸");
        if (rules.RequireArtifact && !entry.IsArtifact)
            return (false, "仅仙器可套装重铸");
        if (string.IsNullOrEmpty(entry.SetName))
            return (false, "该装备无套装属性");
        if (!GradeAtLeast(entry.Grade, rules.MinGrade))
            return (false, $"需要{rules.MinGrade}及以上评级（当前{entry.Grade}）");
        return (true, null);
    }

    public static ArtifactSetEffectDef? ResolveSet(string label, GameConfigStore config) =>
        config.ArtifactSetEffects.Sets.FirstOrDefault(s =>
            string.Equals(s.Key, label, StringComparison.OrdinalIgnoreCase)
            || string.Equals(s.DisplayName, label, StringComparison.OrdinalIgnoreCase)
            || s.NameMarkers.Any(m => m.Contains(label, StringComparison.OrdinalIgnoreCase)));

    public static void ApplySet(EquipEntry entry, ArtifactSetEffectDef set)
    {
        entry.SetKey = set.Key;
        entry.SetName = set.DisplayName;
        var start = entry.Name.IndexOf('『', StringComparison.Ordinal);
        var end = entry.Name.IndexOf('』', start + 1);
        if (start >= 0 && end > start)
            entry.Name = entry.Name[..(start + 1)] + set.DisplayName + entry.Name[end..];
        else if (!entry.Name.Contains(set.DisplayName, StringComparison.Ordinal))
            entry.Name += $"『{set.DisplayName}』";
    }

    public static ArtifactSetEffectDef? PickRandomOtherSet(EquipEntry entry, GameConfigStore config)
    {
        var pool = config.ArtifactSetEffects.Sets
            .Where(s => !string.Equals(s.Key, entry.SetKey, StringComparison.OrdinalIgnoreCase))
            .ToList();
        return pool.Count == 0 ? null : pool[Random.Shared.Next(pool.Count)];
    }

    private static bool GradeAtLeast(string grade, string min)
    {
        var gi = Array.IndexOf(GradeOrder, grade.ToUpperInvariant());
        var mi = Array.IndexOf(GradeOrder, min.ToUpperInvariant());
        return gi >= 0 && mi >= 0 && gi >= mi;
    }
}
