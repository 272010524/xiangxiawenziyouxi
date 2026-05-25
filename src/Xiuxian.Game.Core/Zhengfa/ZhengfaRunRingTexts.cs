namespace Xiuxian.Game.Core.Zhengfa;

public static class ZhengfaRunRingTexts
{
    public static readonly string[] Clients =
    [
        "东倭审判官", "征伐令使", "前线医官", "废墟难民", "昆仑斥候",
        "仙盟书吏", "镇倭校尉", "秘境引路人", "都时粮官", "无辜孩童"
    ];

    public static string PickClient() => Clients[Random.Shared.Next(Clients.Length)];

    public static string FormatSubmitHint(string type, string hint) => type switch
    {
        "explore_once" => "完成一次【秘境#地图编号】（须新发起，停留机遇页不算）",
        "map_taofa" => hint,
        "afk_lilian" => hint.Replace("累计历练", "于战区【历练】累计"),
        "dungeon_once" => "通关副本后【领取副本】领取奖励",
        "forge_once" => "完成一次【锻造#境界#部位】或锻造背包流程",
        "alchemy_once" => "完成一次【炼丹#编号】",
        _ => hint
    };
}
