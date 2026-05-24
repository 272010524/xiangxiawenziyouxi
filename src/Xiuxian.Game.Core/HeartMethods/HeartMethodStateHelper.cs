using System.Text.Json;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.HeartMethods;

internal static class HeartMethodStateHelper
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public static Dictionary<string, int> LoadLevels(PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.HeartMethodsJson) || p.HeartMethodsJson == "{}")
            return new Dictionary<string, int>();
        try { return JsonSerializer.Deserialize<Dictionary<string, int>>(p.HeartMethodsJson, JsonOpts) ?? new(); }
        catch { return new Dictionary<string, int>(); }
    }

    public static void SaveLevels(PlayerEntity p, Dictionary<string, int> levels) =>
        p.HeartMethodsJson = JsonSerializer.Serialize(levels, JsonOpts);

    public static (long Hp, long Atk, long Def, double AfkCultMul) SumBonuses(
        PlayerEntity p, GameConfigStore config)
    {
        var levels = LoadLevels(p);
        long hp = 0, atk = 0, def = 0;
        double cultMul = 0;
        foreach (var m in config.HeartMethods.Methods)
        {
            var lv = levels.GetValueOrDefault(m.Key);
            if (lv <= 0) continue;
            hp += m.HpPerLevel * lv;
            atk += m.AtkPerLevel * lv;
            def += m.DefPerLevel * lv;
            cultMul += m.AfkCultBonusPerLevel * lv;
        }
        return (hp, atk, def, cultMul);
    }
}
