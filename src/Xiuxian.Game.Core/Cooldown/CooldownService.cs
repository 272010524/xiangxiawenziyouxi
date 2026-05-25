using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Cooldown;

public sealed class CooldownService : ICooldownService
{
    public (bool Ok, string? Error) TryUse(PlayerEntity player, string key, int cooldownSeconds) =>
        CooldownHelper.TryUse(player, key, cooldownSeconds);

    public TimeSpan? GetRemaining(PlayerEntity player, string key, int cooldownSeconds)
    {
        var st = CooldownHelper.Load(player);
        if (!st.LastAt.TryGetValue(key, out var last)) return null;
        var remain = last.AddSeconds(cooldownSeconds) - DateTimeOffset.UtcNow;
        return remain > TimeSpan.Zero ? remain : null;
    }
}
