using System.Text.Json;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Treasures;

internal static class TreasureStateHelper
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public static TreasureState Load(PlayerEntity p) =>
        string.IsNullOrWhiteSpace(p.TreasuresJson)
            ? new TreasureState()
            : JsonSerializer.Deserialize<TreasureState>(p.TreasuresJson, JsonOpts) ?? new TreasureState();

    public static void Save(PlayerEntity p, TreasureState s) =>
        p.TreasuresJson = JsonSerializer.Serialize(s, JsonOpts);

    public static TreasureInstance CreateFromTemplate(TreasureTemplate t) => new()
    {
        Key = t.Key,
        Name = t.Name,
        Tier = t.Tier,
        Level = 1,
        Hp = t.Hp,
        Atk = t.Atk,
        Def = t.Def,
        Benming = false
    };

    public static (long Hp, long Atk, long Def) SumEquipped(PlayerEntity p, GameConfigStore config)
    {
        var state = Load(p);
        long hp = 0, atk = 0, def = 0;
        foreach (var idx in state.Slots)
        {
            if (idx < 0 || idx >= state.Bag.Count) continue;
            var t = state.Bag[idx];
            var mul = t.Benming ? 1.5 : 1.0;
            var lvMul = 1.0 + (t.Level - 1) * 0.05;
            hp += (long)(t.Hp * mul * lvMul);
            atk += (long)(t.Atk * mul * lvMul);
            def += (long)(t.Def * mul * lvMul);
        }
        return (hp, atk, def);
    }

    internal sealed class TreasureState
    {
        public List<TreasureInstance> Bag { get; set; } = [];
        public List<int> Slots { get; set; } = [-1, -1, -1, -1];
    }

    internal sealed class TreasureInstance
    {
        public string Key { get; set; } = "";
        public string Name { get; set; } = "";
        public string Tier { get; set; } = "";
        public int Level { get; set; } = 1;
        public int Hp { get; set; }
        public int Atk { get; set; }
        public int Def { get; set; }
        public bool Benming { get; set; }
    }
}
