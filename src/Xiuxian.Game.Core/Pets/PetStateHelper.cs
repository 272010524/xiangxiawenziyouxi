using System.Text.Json;
using Xiuxian.Game.Content.Models;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Pets;

internal static class PetStateHelper
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public static PetState Load(PlayerEntity p) =>
        string.IsNullOrWhiteSpace(p.PetsJson)
            ? new PetState()
            : JsonSerializer.Deserialize<PetState>(p.PetsJson, JsonOpts) ?? new PetState();

    public static void Save(PlayerEntity p, PetState s) =>
        p.PetsJson = JsonSerializer.Serialize(s, JsonOpts);

    public static PetInstance FromTemplate(PetTemplate t) => new()
    {
        Key = t.Key,
        Name = t.Name,
        Tier = t.Tier,
        Level = 1,
        Atk = t.Atk,
        Def = t.Def,
        Hp = t.Hp
    };

    internal sealed class PetState
    {
        public int MainIndex { get; set; } = -1;
        public List<PetInstance> Pets { get; set; } = [];
    }

    internal sealed class PetInstance
    {
        public string Key { get; set; } = "";
        public string Name { get; set; } = "";
        public int Tier { get; set; }
        public int Level { get; set; } = 1;
        public int Atk { get; set; }
        public int Def { get; set; }
        public int Hp { get; set; }
    }
}
