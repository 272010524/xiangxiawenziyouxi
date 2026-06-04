using System.Text.Json;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Constitution;

public sealed class ConstitutionPlayerState
{
    public string? DomainKey { get; set; }
    public bool DomainEnabled { get; set; }
    /// <summary>战斗领域等级 0/1/2；0 仅展示名称。</summary>
    public int DomainLevel { get; set; }
    public int Tier1Progress { get; set; }
    public int Tier2Progress { get; set; }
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
        // 客户确认：体质/领域称谓不加永久战力%；神技加成仍保留（待道果技能书体系）
        var skillBonus = 0;
        foreach (var skKey in state.LearnedDivineSkills)
        {
            var sk = def.DivineSkills.FirstOrDefault(s => s.Key == skKey);
            if (sk is not null) skillBonus += sk.PowerBonusPercent;
        }
        return skillBonus > 0 ? 1.0 + skillBonus / 100.0 : 1.0;
    }
}
