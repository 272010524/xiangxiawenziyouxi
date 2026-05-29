namespace Xiuxian.Game.Core.ExpeditionDungeons;

public static class ExpeditionDungeonFlows
{
    public const string Normal = "expedition_dungeon";
    public const string Hard = "hard_expedition_dungeon";

    public static string ForTier(bool hard) => hard ? Hard : Normal;

    public static string PartyPurpose(bool hard, int dungeonId) =>
        hard ? $"hard_expedition_dungeon:{dungeonId}" : $"expedition_dungeon:{dungeonId}";
}
