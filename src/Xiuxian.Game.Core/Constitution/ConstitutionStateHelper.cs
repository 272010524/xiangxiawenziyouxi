using System.Text.Json;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Constitution;

internal sealed class ConstitutionPlayerState
{
    public bool DomainEnabled { get; set; } = true;
    public int DomainLevel { get; set; } = 1;
    public List<string> OwnedKeys { get; set; } = ["innate"];
    public List<string> LearnedDivineSkills { get; set; } = [];
}

internal static class ConstitutionStateHelper
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public static ConstitutionPlayerState Load(PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.ConstitutionJson) || p.ConstitutionJson == "{}")
            return new ConstitutionPlayerState();
        try { return JsonSerializer.Deserialize<ConstitutionPlayerState>(p.ConstitutionJson, JsonOpts) ?? new(); }
        catch { return new ConstitutionPlayerState(); }
    }

    public static void Save(PlayerEntity p, ConstitutionPlayerState s) =>
        p.ConstitutionJson = JsonSerializer.Serialize(s, JsonOpts);

    public static ConstitutionDef? GetActiveDef(PlayerEntity p, GameConfigStore config) =>
        config.Constitution.Constitutions.FirstOrDefault(c => c.Key == p.ConstitutionKey)
        ?? config.Constitution.Constitutions.FirstOrDefault(c => c.Key == config.Constitution.DefaultKey);

    public static double GetCombatPowerMultiplier(PlayerEntity p, GameConfigStore config) =>
        GetCombatPowerMultiplier(p, config, minDomainLevel: 0);

    /// <param name="minDomainLevel">征伐副本等场景可强制按至少 N 级领域结算（如 2 级）。</param>
    public static double GetCombatPowerMultiplier(PlayerEntity p, GameConfigStore config, int minDomainLevel)
    {
        var state = Load(p);
        if (!state.DomainEnabled) return 1.0;
        var def = GetActiveDef(p, config);
        if (def is null) return 1.0;
        var effectiveLevel = Math.Max(state.DomainLevel, minDomainLevel);
        var domainBonus = effectiveLevel >= 2
            ? def.DomainLevel2BonusPercent
            : def.DomainLevel1BonusPercent;
        var skillBonus = 0;
        foreach (var skKey in state.LearnedDivineSkills)
        {
            var sk = def.DivineSkills.FirstOrDefault(s => s.Key == skKey);
            if (sk is not null) skillBonus += sk.PowerBonusPercent;
        }
        return 1.0 + (domainBonus + skillBonus) / 100.0;
    }
}
