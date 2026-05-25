namespace Xiuxian.Game.Core.Economy;

/// <summary>玩法 JSON 与背包中历史重复 key 的统一映射。</summary>
public static class EconomyItemKeys
{
    public static string Normalize(string itemKey)
    {
        if (string.IsNullOrWhiteSpace(itemKey)) return itemKey;
        return itemKey switch
        {
            "wunian_fu" => "wunianfu",
            "panshiling" => "pan_chumen",
            "fabao_origin" => "fabao_benyuan",
            _ => itemKey
        };
    }

    /// <summary>消耗时按别名顺序查找背包存量。</summary>
    public static IEnumerable<string> ConsumptionCandidates(string itemKey)
    {
        var n = Normalize(itemKey);
        yield return n;
        if (!n.Equals(itemKey, StringComparison.OrdinalIgnoreCase))
            yield return itemKey;
    }
}
