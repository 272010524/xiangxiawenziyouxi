using System.Reflection;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Commands.Formatting;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class HelpCommandHandler(XiuxianDbContext db) : ICommandHandler
{
    public string Name => "菜单";
    public IEnumerable<string> Aliases => ["帮助", "help", "指令", "玩法提示"];

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var ver = Assembly.GetEntryAssembly()?.GetName().Version?.ToString() ?? "0.2.0";
        var body = new StringBuilder(WeChatMenuLayout.Format(ver, MenuShortLabels));

        var p = await db.Players.AsNoTracking()
            .FirstOrDefaultAsync(x => x.WxId == context.Message.SenderWxId, cancellationToken);
        body.AppendLine();
        body.AppendLine("----📖新手指引----");
        body.AppendLine("【怎么玩】一天流程与 UID 说明");

        if (p is not null && PlayerFlagsHelper.IsGm(p))
        {
            body.AppendLine("----🛡️GM（已授权）----");
            body.AppendLine("【GM菜单】【GM设置等级#120】【GM灵石#99999】");
        }

        return CommandResult.Reply(body.ToString());
    }

    /// <summary>菜单展示用短名（2~5字），实际指令仍用【完整名】发送。</summary>
    private static readonly string[] MenuShortLabels =
    [
        "注册", "属性", "升级", "背包", "绑群", "地图", "移图", "历练",
        "止历练", "打坐", "止打坐", "状态", "洞府", "升洞府", "升灵阵", "种植",
        "收获", "领种子", "挑战BOSS", "图鉴", "活图鉴", "专精", "选专精", "技能",
        "学技能", "体质", "悟体质", "域开", "域关", "神技", "灵根", "选灵根",
        "灵根技", "异灵根", "道果", "开道果", "师徒", "拜师", "收徒", "出师",
        "延时令", "洗练", "附灵", "仙气", "贵族", "买贵族", "结婚", "灵脉争",
        "争夺", "灵脉榜", "生活技", "矿区", "药区", "移挖矿", "挖矿", "止挖矿",
        "移采药", "采药", "止采药", "丹背包", "炼丹", "用丹", "锻背包", "锻造",
        "潜能", "分力量", "洗潜能", "副本", "进副本", "领副本", "跑环", "交跑环",
        "跳过环", "环重置", "乐园", "骰子", "红包园", "飞升", "混沌突", "宙主升",
        "选道途", "终局突", "元婴", "探索", "仙缘", "鉴仙缘", "仙盟", "盟列表",
        "创仙盟", "盟捐献", "轮道", "重匹配", "日常", "领日常", "签到", "怎么玩",
        "镇倭塔", "挑战塔", "扫荡塔", "快速挑战镇倭塔", "查看妖兽属性", "镇倭塔战斗过程",
        "法宝", "法宝包", "装法宝", "昆仑", "昆捐献",
        "昆兑换", "修炼", "灵宠", "领灵宠", "换灵宠", "合灵宠", "钓鱼", "抛竿",
        "征伐", "伐队伍", "东征", "诸神昏", "伐挑战", "领征伐", "征伐令", "心法",
        "升心法", "突心法", "感悟转", "换心解", "困副本", "进困本", "困挑战", "领困本",
        "征伐本", "困征伐", "建征队", "进征本", "散征本", "征本战", "兑征次",
        "道侣", "求结缘", "同意缘", "双修", "比武场", "进比武", "挑战", "退比武",
        "建队伍", "邀组队", "我队伍", "3v3", "匹排位", "排位榜", "查红名", "红名",
        "赦免令", "商城", "万仙", "购买", "兑灵晶", "时空", "行军", "止行军",
        "野PK", "决斗", "决斗攻", "认输", "盟战", "战榜", "宣战",
        "魅力", "送花", "魅力榜", "仙奴", "奴3v3", "赎身", "退战",
        "公告", "ping",
    ];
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
            注册·84图·自动挂机结算·轮道·跑环·终局360
            【怎么玩】【菜单】查看指令（简称可直接发）
            数据自动保存至本地数据库
            ==================
            """));
    }
}
