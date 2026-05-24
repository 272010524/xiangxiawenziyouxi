using System.Text.Json;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.HeartMethods;

internal sealed class HeartMethodPlayerState
{
    public Dictionary<string, int> Levels { get; set; } = new();
    public Dictionary<string, int> Caps { get; set; } = new();
}

internal static class HeartMethodStateHelper
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public static HeartMethodPlayerState LoadState(PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.HeartMethodsJson) || p.HeartMethodsJson == "{}")
            return new HeartMethodPlayerState();
        try
        {
            var state = JsonSerializer.Deserialize<HeartMethodPlayerState>(p.HeartMethodsJson, JsonOpts);
            if (state is not null && state.Levels.Count + state.Caps.Count > 0)
                return state;
            var legacy = JsonSerializer.Deserialize<Dictionary<string, int>>(p.HeartMethodsJson, JsonOpts);
            if (legacy is not null)
                return new HeartMethodPlayerState { Levels = legacy };
        }
        catch
        {
            try
            {
                var legacy = JsonSerializer.Deserialize<Dictionary<string, int>>(p.HeartMethodsJson, JsonOpts);
                if (legacy is not null) return new HeartMethodPlayerState { Levels = legacy };
            }
            catch { /* ignore */ }
        }
        return new HeartMethodPlayerState();
    }

    public static Dictionary<string, int> LoadLevels(PlayerEntity p) => LoadState(p).Levels;

    public static void SaveState(PlayerEntity p, HeartMethodPlayerState state) =>
        p.HeartMethodsJson = JsonSerializer.Serialize(state, JsonOpts);

    public static int GetCap(PlayerEntity p, HeartMethodDef def, HeartMethodsConfigFile cfg)
    {
        var state = LoadState(p);
        if (state.Caps.TryGetValue(def.Key, out var cap)) return cap;
        return def.MaxLevel;
    }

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
