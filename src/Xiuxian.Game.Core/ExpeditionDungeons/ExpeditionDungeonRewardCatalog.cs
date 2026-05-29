namespace Xiuxian.Game.Core.ExpeditionDungeons;

/// <summary>征伐副本奖励表（东征 / 诸神黄昏 / 地狱多 BOSS 倍率）。</summary>
internal static class ExpeditionDungeonRewardCatalog
{
    internal const int LevelBonusFromLevel = 281;
    internal const long LevelBonusPerLevel = 10_000;
    internal const double UltimateBossMultiplier = 1.20;

    internal static BaseRewardTier GetBase(int dungeonId) => dungeonId switch
    {
        1 => new BaseRewardTier(300_000, 300_000, 800_000),
        _ => new BaseRewardTier(500_000, 500_000, 1_600_000)
    };

    /// <summary>第 6–7 次挑战：东征 2 BOSS、诸神黄昏 2–3 BOSS，奖励按 BOSS 数量倍率。</summary>
    internal static int ResolveHellBossCount(int dungeonId, int runNumberAfterWin)
    {
        if (runNumberAfterWin is not (6 or 7)) return 1;
        return dungeonId switch
        {
            1 => 2,
            _ => runNumberAfterWin == 7 ? 3 : 2
        };
    }

    internal static readonly string[] EastFixedConsumables =
    [
        "pill_shenji_longhu",
        "pill_shenji_jianren",
        "pill_shenji_changchun"
    ];

    internal static readonly string[] TwilightFixedConsumables =
    [
        "pill_shenji_longhu",
        "pill_shenji_jianren",
        "pill_shenji_changchun",
        "pill_shenji_jingling",
        "pill_shenji_pojun"
    ];

    internal static readonly string[] EastRandomPool =
    [
        "xilian_shi", "modao_fragment", "tiandao_fragment", "shenge_fragment",
        "zhenpan_fragment", "dao_guo_fragment", "xingxiang_fragment"
    ];

    internal static readonly string[] TwilightRandomPool =
    [
        "lingxian_cailian", "totem_fragment", "qibao_miaoshu", "zhenlong_jingxue",
        "ronghe_zhixin", "tiandao_fragment", "moshen_yihai", "shenge",
        "shenjie_fuling_fu", "pet_chaos_beast_6"
    ];

    internal readonly record struct BaseRewardTier(long Stones, long Cultivation, long Insight);
}
