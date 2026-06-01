namespace Xiuxian.Game.Core.Gm;

public static class GmOpsConstants
{
    public const string RunNormalDungeon = "normal";
    public const string RunHardDungeon = "hard";
    public const string RunExpeditionDungeon = "expedition_dungeon";
    public const string RunBattlefield = "battlefield";
    public const string RunTrial = "trial";

    public static readonly IReadOnlyDictionary<string, string> AttributeKeys = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["生命"] = "hp",
        ["攻击"] = "atk",
        ["防御"] = "def",
        ["命中"] = "hit",
        ["闪避"] = "dodge",
        ["暴击"] = "crit",
        ["韧性"] = "res",
        ["体质"] = "pot_constitution",
        ["力量"] = "pot_strength",
        ["耐力"] = "pot_endurance",
        ["敏捷"] = "pot_agility",
        ["潜能"] = "potential",
    };

    public static readonly IReadOnlyDictionary<string, string> LifeSkillKeys = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["采药"] = "herb",
        ["挖矿"] = "mine",
        ["采矿"] = "mine",
        ["锻造"] = "forge",
        ["钓鱼"] = "fishing",
        ["炼丹"] = "alchemy",
    };

    public static readonly IReadOnlyDictionary<string, string> DungeonTokenKeys = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["普通副本"] = RunNormalDungeon,
        ["困难副本"] = RunHardDungeon,
    };

    public static readonly IReadOnlyDictionary<string, string> RunCountKeys = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["征伐副本"] = RunExpeditionDungeon,
        ["战场"] = RunBattlefield,
        ["试炼"] = RunTrial,
    };

    public static bool TryParseRunKey(string label, out string key) =>
        DungeonTokenKeys.TryGetValue(label, out key!) || RunCountKeys.TryGetValue(label, out key!);
}
