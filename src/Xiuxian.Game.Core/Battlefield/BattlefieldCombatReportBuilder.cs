namespace Xiuxian.Game.Core.Battlefield;

public static class BattlefieldCombatReportBuilder
{
    public static string Build(
        BattlefieldCombatSettlementLine line,
        string title)
    {
        var mvp = line.IsTopMvp ? "顶级MVP" :
            line.IsWinMvp ? "胜方MVP" :
            line.IsLoseMvp ? "败方MVP" : "";
        var mvpPart = string.IsNullOrEmpty(mvp) ? "" : $" {mvp}";
        var winMerit = line.Won ? line.MeritBase : 0;
        var loseMerit = line.Won ? 0 : 0;
        var afkLine = line.MeritAfkPenalty < 0
            ? $"失败扣分:{line.MeritAfkPenalty}（挂机惩罚机制）"
            : "失败扣分:0";
        var starLine = line.StarsDelta switch
        {
            > 0 => $"增加星星:+{line.StarsDelta}",
            < 0 => $"扣除星星:{line.StarsDelta}",
            _ => line.Won ? "增加星星:0" : "扣除星星:0"
        };
        return $"""
            {title}
            本场数据：输出{line.OutputShare:P0} 承伤{line.TankShare:P0}{mvpPart}
            胜利积分:{winMerit} 失败扣分:{(line.Won ? 0 : loseMerit)}
            击败玩家积分:{line.MeritKills}
            {starLine}
            共获得积分:{line.MeritTotal}
            {(line.WasAfk && line.MeritAfkPenalty < 0 ? afkLine : "")}
            """.Trim();
    }
}
