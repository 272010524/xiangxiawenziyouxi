using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Xiuxian.Game.Content.Models;

public sealed class GuildWarConfigFile
{
    [Browsable(false)]
    public int Version { get; set; } = 1;
    [Display(Name = "报名消耗功勋")]
    public long RegisterCostMerit { get; set; } = 5000;
    [Display(Name = "每赛季场次")]
    public int BattlesPerSeason { get; set; } = 3;
    [Display(Name = "胜利功勋奖励")]
    public long WinMeritReward { get; set; } = 2000;
    [Display(Name = "失败功勋奖励")]
    public long LoseMeritReward { get; set; } = 500;
    [Display(Name = "成员修为奖励")]
    public int CultivationRewardPerMember { get; set; } = 5000;
}
