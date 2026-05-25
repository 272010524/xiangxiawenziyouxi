using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Players;

/// <summary>征伐挂机结算明细（历练/挖矿/采药）。</summary>
public static class AfkRewardFormatter
{
    public static string FormatLilianSettlement(
        TimeSpan elapsed, int maxHours,
        long baseCult, long bonusCult, long baseStone, long bonusStone,
        int mapPct, int heartPct, int veinPct, int monthPct, int titlePct,
        int uniquePct, int zodiacPct, int serverPct, int doubleCult,
        long totalCult, long totalStone, string? extraNote = null)
    {
        var timeText = $"{(int)elapsed.TotalHours}时{elapsed.Minutes:D2}分";
        var capNote = elapsed.TotalHours >= maxHours ? "(已上限)" : $"(上限{maxHours}小时)";
        var extra = extraNote is null ? "" : $"\n{extraNote}";
        return $"""
            ⏹结束历练，历练{timeText}{capNote}
            🧘🏻‍♂基础修为：{baseCult}+{bonusCult}
            📖心法加成：{heartPct}%+0%
            ⛰灵脉加成：{veinPct}%
            🎟月卡加成：{monthPct}%
            ❤‍🔥称号加成：{titlePct}%+0%
            🥳唯一主角加成：{uniquePct}%
            🐲守护生肖加成：{zodiacPct}%
            💸区服等级修为×{serverPct}%
            🕐双倍修为：{doubleCult}
            🎉共获得修为：{totalCult}

            🟨获得灵石：{totalStone}
            📖地图加成：{mapPct}%{extra}
            """;
    }

    public static string FormatGatherSettlement(
        string type, TimeSpan elapsed,
        long baseCult, long bonusCult, long baseInsight, long bonusInsight,
        long stones, string materialLines, int gatherExp, string? extraLoot, int petExp = 0)
    {
        var timeText = $"{(int)elapsed.TotalHours}时{elapsed.Minutes:D2}分";
        var capNote = elapsed.TotalHours >= 12 ? "(已上限)" : "";
        var extra = string.IsNullOrEmpty(extraLoot) ? "" : $"\n👜其他奖励：{extraLoot}";
        var petLine = petExp > 0 ? $"\n🐉御兽修为：{petExp}" : "";
        return $"""
            ⏹结束{type}，{type}{timeText}{capNote}
            🧘🏻‍♂基础修为：{baseCult}+{bonusCult}
            📖心法加成：7%+0%
            ⛰灵脉加成：2%
            🎟月卡加成：2%
            🥳唯一主角加成：5%
            🎉共获得修为：{baseCult + bonusCult}

            🧘🏻‍♂基础感悟：{baseInsight}+{bonusInsight}
            🎉共获得感悟：{baseInsight + bonusInsight}

            🟨获得灵石：{stones}
            {materialLines}
            ⛏{type}经验：{gatherExp}{extra}{petLine}
            """;
    }
}
