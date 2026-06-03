namespace Xiuxian.Game.Core.Conquest;

public static class ConquestAncestorSetConstants
{
    public const string SourceConquestAncestor = "conquest_ancestor";
    public const string SetKey = "ancestor_set";
    public const int MaxDropRecords = 10;

    public static readonly Dictionary<string, string> PartToSlot = new(StringComparer.Ordinal)
    {
        ["武器"] = "weapon",
        ["衣服"] = "clothes",
        ["帽子"] = "hat",
        ["腰带"] = "belt",
        ["手镯"] = "bracelet",
        ["鞋子"] = "shoes",
    };
}
