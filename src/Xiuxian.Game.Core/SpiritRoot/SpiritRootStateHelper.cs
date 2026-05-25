using System.Text.Json;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.SpiritRoot;

internal sealed class SpiritRootPlayerState
{
    public string? WuxingElement { get; set; }
    public Dictionary<string, int> WuxingSkillLevels { get; set; } = new();
    public string? VariantKey { get; set; }
    public int VariantSkillLevel { get; set; }
    public Dictionary<string, int>? VariantAptitude { get; set; }
}

internal static class SpiritRootStateHelper
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public static SpiritRootPlayerState Load(PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.SpiritRootJson) || p.SpiritRootJson == "{}")
            return new SpiritRootPlayerState();
        try { return JsonSerializer.Deserialize<SpiritRootPlayerState>(p.SpiritRootJson, JsonOpts) ?? new(); }
        catch { return new SpiritRootPlayerState(); }
    }

    public static void Save(PlayerEntity p, SpiritRootPlayerState s) =>
        p.SpiritRootJson = JsonSerializer.Serialize(s, JsonOpts);

    public static (long Hp, long Atk, long Def, long Hit) SumBonuses(PlayerEntity p, GameConfigStore config)
    {
        var st = Load(p);
        long hp = 0, atk = 0, def = 0, hit = 0;
        foreach (var sk in config.SpiritRoots.WuxingSkills)
        {
            var lv = st.WuxingSkillLevels.GetValueOrDefault(sk.Key);
            if (lv <= 0) continue;
            hp += sk.HpPerLevel * lv;
            atk += sk.AtkPerLevel * lv;
            def += sk.DefPerLevel * lv;
            hit += sk.HitPerLevel * lv;
        }
        if (!string.IsNullOrEmpty(st.VariantKey))
        {
            var v = config.SpiritRoots.Variants.FirstOrDefault(x => x.Key == st.VariantKey);
            if (v is not null) atk += v.AtkPerLevel * st.VariantSkillLevel;
        }
        return (hp, atk, def, hit);
    }
}
