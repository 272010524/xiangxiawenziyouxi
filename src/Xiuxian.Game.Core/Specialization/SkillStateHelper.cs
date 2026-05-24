using System.Text.Json;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Specialization;

internal static class SkillStateHelper
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public static Dictionary<string, int> LoadLevels(PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.SkillsJson) || p.SkillsJson == "{}")
            return new Dictionary<string, int>();
        try { return JsonSerializer.Deserialize<Dictionary<string, int>>(p.SkillsJson, JsonOpts) ?? new(); }
        catch { return new Dictionary<string, int>(); }
    }

    public static void SaveLevels(PlayerEntity p, Dictionary<string, int> levels) =>
        p.SkillsJson = JsonSerializer.Serialize(levels, JsonOpts);

    public static (long Hp, long Atk, long Def, long Hit, long Dodge, long Crit, long Res) SumBonuses(
        PlayerEntity p, GameConfigStore config)
    {
        if (string.IsNullOrEmpty(p.SpecializationKey)) return (0, 0, 0, 0, 0, 0, 0);
        var levels = LoadLevels(p);
        long hp = 0, atk = 0, def = 0, hit = 0, dodge = 0, crit = 0, res = 0;
        foreach (var sk in config.Specialization.Skills.Where(s => s.Spec == p.SpecializationKey))
        {
            var lv = levels.GetValueOrDefault(sk.Key);
            if (lv <= 0) continue;
            hp += sk.HpPerLevel * lv;
            atk += sk.AtkPerLevel * lv;
            def += sk.DefPerLevel * lv;
            hit += sk.HitPerLevel * lv;
            dodge += sk.DodgePerLevel * lv;
            crit += sk.CritPerLevel * lv;
            res += sk.ResPerLevel * lv;
        }
        return (hp, atk, def, hit, dodge, crit, res);
    }
}
