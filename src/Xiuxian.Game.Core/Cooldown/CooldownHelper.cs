using System.Text.Json;
using Xiuxian.Game.Content;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Cooldown;

internal sealed class CooldownState
{
    public Dictionary<string, DateTimeOffset> LastAt { get; set; } = new();
}

internal static class CooldownHelper
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public static CooldownState Load(PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.CooldownsJson) || p.CooldownsJson == "{}")
            return new CooldownState();
        try { return JsonSerializer.Deserialize<CooldownState>(p.CooldownsJson, JsonOpts) ?? new(); }
        catch { return new CooldownState(); }
    }

    public static void Save(PlayerEntity p, CooldownState s) =>
        p.CooldownsJson = JsonSerializer.Serialize(s, JsonOpts);

    public static (bool Ok, string? Error) TryUse(PlayerEntity p, string key, int cooldownSeconds)
    {
        var st = Load(p);
        if (st.LastAt.TryGetValue(key, out var last))
        {
            var remain = last.AddSeconds(cooldownSeconds) - DateTimeOffset.UtcNow;
            if (remain > TimeSpan.Zero)
                return (false, $"冷却中 {(int)remain.TotalSeconds} 秒");
        }
        st.LastAt[key] = DateTimeOffset.UtcNow;
        Save(p, st);
        return (true, null);
    }
}
