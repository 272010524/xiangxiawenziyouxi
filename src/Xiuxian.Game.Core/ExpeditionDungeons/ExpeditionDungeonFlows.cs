namespace Xiuxian.Game.Core.ExpeditionDungeons;

public static class ExpeditionDungeonFlows
{
    public const string Normal = "expedition_dungeon";
    public const string Hard = "hard_expedition_dungeon";

    public static string ForTier(bool hard) => hard ? Hard : Normal;

    public static string PartyPurpose(bool hard, int dungeonId) =>
        hard ? $"hard_expedition_dungeon:{dungeonId}" : $"expedition_dungeon:{dungeonId}";

    public static bool TryParsePartyPurpose(string? purpose, out bool hard, out int dungeonId)
    {
        hard = false;
        dungeonId = 0;
        if (string.IsNullOrWhiteSpace(purpose)) return false;
        string prefix;
        if (purpose.StartsWith("hard_expedition_dungeon:", StringComparison.OrdinalIgnoreCase))
        {
            hard = true;
            prefix = "hard_expedition_dungeon:";
        }
        else if (purpose.StartsWith("expedition_dungeon:", StringComparison.OrdinalIgnoreCase))
        {
            prefix = "expedition_dungeon:";
        }
        else return false;

        return int.TryParse(purpose[prefix.Length..], out dungeonId) && dungeonId > 0;
    }

    public static bool IsFlow(string? flow) =>
        string.Equals(flow, Normal, StringComparison.OrdinalIgnoreCase)
        || string.Equals(flow, Hard, StringComparison.OrdinalIgnoreCase);
}
