using System.Text.Json;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Players;

internal sealed class PlayerFlagsState
{
    public bool AfkExtendedHours { get; set; }
}

internal static class PlayerFlagsHelper
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public static PlayerFlagsState Load(PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.PlayerFlagsJson) || p.PlayerFlagsJson == "{}")
            return new PlayerFlagsState();
        try { return JsonSerializer.Deserialize<PlayerFlagsState>(p.PlayerFlagsJson, JsonOpts) ?? new(); }
        catch { return new PlayerFlagsState(); }
    }

    public static void Save(PlayerEntity p, PlayerFlagsState s) =>
        p.PlayerFlagsJson = JsonSerializer.Serialize(s, JsonOpts);

    public static int GetMaxAfkHours(PlayerEntity p, int normal, int extended) =>
        Load(p).AfkExtendedHours ? extended : normal;
}
