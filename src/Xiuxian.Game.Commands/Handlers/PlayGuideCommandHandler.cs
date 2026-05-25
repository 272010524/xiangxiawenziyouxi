using Xiuxian.Game.Abstractions.Commands;

namespace Xiuxian.Game.Commands.Handlers;

/// <summary>一天怎么玩 / 新手指引。</summary>
public sealed class PlayGuideCommandHandler : ICommandHandler
{
    public string Name => "怎么玩";
    public IEnumerable<string> Aliases => ["玩法", "新手指引", "一天怎么玩"];

    public Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken) =>
        Task.FromResult(CommandResult.Reply("""
            =====📖仙途·一天怎么玩=====
            ①【注册】→【属性】看 UID（社交填此数字）
            ② 挂机产资源（满12h自动结算，延时令24h）
               【历练】【打坐】【挖矿】【采药】
            ③【升级】吃修为 →【炼丹#】【锻造#】
            ④【副本】【跑环】【领日常】【签到】
            ⑤ 社交：【创仙盟#名】【请求结缘#UID】
               【拜师#UID】 PVP：【轮道】【比武场】
            ⑥ 中后期：塔/昆仑/征伐/元婴/心法
            ⑦ Lv.280+【飞升境界】→终局 Lv.360
            ==================
            【菜单】全部指令（简称可直接发）
            多群绑定数据互通；【绑定本群】
            封群换群：【切换绑定#旧群ID】
            """));
}
