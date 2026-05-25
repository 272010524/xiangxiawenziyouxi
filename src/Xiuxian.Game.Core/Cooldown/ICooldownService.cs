using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Cooldown;

public interface ICooldownService
{
    (bool Ok, string? Error) TryUse(PlayerEntity player, string key, int cooldownSeconds);
    TimeSpan? GetRemaining(PlayerEntity player, string key, int cooldownSeconds);
}
