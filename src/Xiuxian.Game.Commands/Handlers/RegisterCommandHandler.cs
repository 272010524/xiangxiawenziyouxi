using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Players;
using Xiuxian.Game.Core.Zhengfa;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class RegisterCommandHandler(IPlayerService players) : ICommandHandler
{
    public string Name => "注册";
    public IEnumerable<string> Aliases => ["开始", "进入游戏"];

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var wxId = context.Message.SenderWxId;
        if (context.Args.Count < 2)
            return CommandResult.Reply(ZhengfaTexts.RegisterFormatError);

        var displayName = context.Args[0].Trim();
        var gender = context.Args[1].Trim();
        var (created, player, error) = await players.RegisterAsync(wxId, displayName, gender, cancellationToken);

        if (!created)
        {
            if (error == "已注册")
            {
                return CommandResult.Reply($"""
                    道友已注册为【{player.NickName}】
                    【属性】【征伐】【选择基础灵根#土系】
                    """);
            }
            return CommandResult.Reply(error ?? ZhengfaTexts.RegisterFormatError);
        }

        return CommandResult.Reply($"""
            🎉注册成功！尊敬的【{displayName}】
            🎉歼灭倭寇，驱除鞑虏，征伐诸神，壮我中华，伟大的修仙者靠你了!
            🗺【移动地图#1】，然后【历练】开始征伐修炼之旅。
            👀【征伐】可以查看各种玩法列表。
            ✊【潜能】可以分配潜能点数。
            🧘🏻‍♂【心法】可以查看升级新手奖励心法。
            🆘【新手攻略】查看游戏各方面详细讯息。
            👨‍🏫发送【选择基础灵根#系列】可直接获取基础灵根和相对技能，91级后【选择变异灵根#系列】！
            👨‍🏫发送【新手礼包】可直接领取新手资源！使用外G脚本，恶意BUG获益必封！
            """);
    }
}
