using Xiuxian.Game.Abstractions.Guild;

namespace Xiuxian.Game.Core.Guild;

/// <summary>仙盟战赛季匹配触发条件（原 GuildWarTickHostedService 逻辑）。</summary>
public static class GuildWarSeasonTickHelper
{
    public static bool ShouldRunSeasonBattle(GuildWarSeasonState season)
    {
        var cn = DateTime.UtcNow.AddHours(8);
        if (cn.DayOfWeek != DayOfWeek.Monday || cn.Hour < 4)
            return false;
        if (season.LastTickAt is { } last && last.AddDays(6) > DateTimeOffset.UtcNow)
            return false;
        return season.RegisteredGuildIds.Count >= 2;
    }
}
