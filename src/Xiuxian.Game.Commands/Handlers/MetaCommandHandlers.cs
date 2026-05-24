using Xiuxian.Game.Abstractions.Commands;
using System.Reflection;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class HelpCommandHandler : ICommandHandler
{
    public string Name => "菜单";
    public IEnumerable<string> Aliases => ["帮助", "help", "指令", "玩法提示", "征伐"];

    public Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var ver = Assembly.GetEntryAssembly()?.GetName().Version?.ToString() ?? "0.2.0";
        const string text = """
            =====🧙仙途菜单🧙=====
            【注册】【属性】【升级】【背包】
            【地图】【移动地图#编号】【历练】【结束历练】
            【洞府】【升级洞府】【升级灵阵】【种植】【一键收获】【领取种子】
            【打坐】【结束打坐】【状态】
            【查看专精】【选择专精#key】【技能】【学习技能#key】（Lv.11+）
            【查看体质】【觉醒体质#key】【领域开】【领域关】【领悟神技#key】（Lv.91+）
            【灵根】【选择灵根#五行】【学习灵根技能#key】【选择异灵根#变异】（31/91级）
            【道果】【开启道果】
            【师徒】【拜师#UID】【同意收徒#UID】【出师】【使用延时令】
            【洗练】【附灵】【领取仙气】
            【贵族】【购买贵族#key】【结婚#UID】
            【灵脉争夺】【争夺#编号】【灵脉排行】（Lv.91+）
            【生活技能】【挖矿区域】【采药区域】
            【移动挖矿#编号】【挖矿】【结束挖矿】
            【移动采药#编号】【采药】【结束采药】
            【炼丹背包】【炼丹#编号】【丹药#编号】
            【锻造背包】【锻造#编号】
            【潜能】【分配力量#n】…【潜能洗点】
            【副本】【进入副本#编号】【领取副本】
            【跑环】【提交跑环】【跳过跑环】【跑环重置】
            【数字乐园】【乐园骰子#大#1000】【乐园红包#单#1000】
            【飞升境界】【混沌突破】【宙主飞升】【选择道途#创世】【终局突破】
            【元婴】【探索#地图】【仙缘】【鉴定仙缘】
            【仙盟】【仙盟列表】【创建仙盟#名】【仙盟捐献#倍数】
            【论道】【论道#编号】【重新匹配】
            【日常】【领取日常】【签到】
            【镇倭塔】【挑战镇倭塔】【扫荡镇倭塔】
            【法宝】【法宝背包】【装备法宝#槽#序号】
            【昆仑山】【昆仑山捐献】【昆仑山兑换】【修炼#时】
            【挑战BOSS】【图鉴】【激活图鉴#编号】
            【灵宠】【领取灵宠#编号】【切换灵宠#编号】【合成灵宠】
            【钓鱼】【抛竿#水域】
            【征伐】【征伐队伍】【东征】【诸神黄昏】【征伐挑战】【领取征伐】【使用征伐令】
            【心法】【升级心法#key】【突破心法#key】【感悟转化#数量】【兑换心法真解#批数】
            【困难副本】【进入困难副本#编号】【困难副本挑战】【领取困难副本】
            【道侣】【请求结缘#UID】【同意结缘】【双修】
            【比武场】【进入比武场】【挑战#UID】【退出比武场】
            【创建队伍】【邀请组队#UID】【我的队伍】【困难副本】
            【排位3V3】【匹配排位】【排位榜】
            【查红名】【红名】【使用赦免令】
            【公告】【ping】
            ==================
            属性面板显示UID供结缘/比武挑战
            """;
        return Task.FromResult(CommandResult.Reply($"v{ver}\n{text}"));
    }
}

public sealed class AnnouncementCommandHandler : ICommandHandler
{
    public string Name => "公告";

    public Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var ver = Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.2.0";
        return Task.FromResult(CommandResult.Reply($"""
            =====📢公告📢=====
            仙途修真文字版 v{ver}
            当前已开放：注册、属性、升级、地图历练、洞府打坐
            数据自动保存至本地数据库
            ==================
            """));
    }
}
