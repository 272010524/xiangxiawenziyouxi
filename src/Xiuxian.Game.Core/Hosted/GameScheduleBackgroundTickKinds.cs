namespace Xiuxian.Game.Core.Hosted;

/// <summary>activity_schedule.json → backgroundTicks[].kind 合法取值。</summary>
public static class GameScheduleBackgroundTickKinds
{
    public const string HeavenlyCourt = "heavenlyCourt";
    public const string WorldBoss = "worldBoss";
    public const string GuildWar = "guildWar";
    public const string CharmWeekly = "charmWeekly";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        HeavenlyCourt, WorldBoss, GuildWar, CharmWeekly
    };
}
