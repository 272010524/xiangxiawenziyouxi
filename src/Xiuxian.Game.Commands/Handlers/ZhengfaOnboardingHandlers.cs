using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.SpiritRoot;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Zhengfa;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class ChooseBasicSpiritRootHandler(
    GameConfigStore config,
    ISpiritualRootGameplayService gameplay,
    ISpiritRootService spiritRoot) : ICommandHandler
{
    public string Name => "选择基础灵根";
    public IEnumerable<string> Aliases => ["选择灵根", "基础灵根"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (context.Args.Count == 0)
            return CommandResult.Reply("用法：【选择基础灵根#金/木/水/火/土系】");
        if (config.IsSpiritualRootGameplayActive)
        {
            var (ok, reply) = await gameplay.ChooseBaseRootAsync(context.Message.SenderWxId, context.Args[0], ct);
            return CommandResult.Reply(reply);
        }
        var (legacyOk, legacyReply) = await spiritRoot.ChooseBasicSeriesAsync(context.Message.SenderWxId, context.Args[0], ct);
        return CommandResult.Reply(legacyReply);
    }
}

public sealed class ChooseVariantSpiritRootHandler(
    GameConfigStore config,
    ISpiritualRootGameplayService gameplay,
    ISpiritRootService spiritRoot) : ICommandHandler
{
    public string Name => "选择变异灵根";
    public IEnumerable<string> Aliases => ["变异灵根"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (config.IsSpiritualRootGameplayActive)
        {
            if (context.Args.Count == 0)
                return CommandResult.Reply("用法：【选择变异灵根#雷/风/冰/阳/暗系】");
            var (ok, reply) = await gameplay.ChooseVariantRootAsync(context.Message.SenderWxId, context.Args[0], ct);
            return CommandResult.Reply(reply);
        }
        if (context.Args.Count == 0)
            return CommandResult.Reply(await spiritRoot.ShowVariantSpiritRootAsync(context.Message.SenderWxId, ct));
        var (legacyOk, legacyReply) = await spiritRoot.ChooseVariantSeriesAsync(context.Message.SenderWxId, context.Args[0], ct);
        return CommandResult.Reply(legacyReply);
    }
}

public sealed class ZhengfaGuideHandler : ICommandHandler
{
    public string Name => "征伐";
    public IEnumerable<string> Aliases => ["征伐玩法"];
    public Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        Task.FromResult(CommandResult.Reply("""
            =====⚔征伐·玩法目录=====
            【注册#昵称#性别】【选择基础灵根#土系】
            【地图】【移动地图#编号】【历练】【状态】
            【世界BOSS】【讨伐世界BOSS】全服文字征伐
            【挑战BOSS】群内 A / 技能名 战斗
            【附近玩家】【突袭#UID】
            【我的装备】【矿石商城】【购买矿石#1】
            【变异灵根】91级+【选择变异灵根#雷】
            【新手攻略】【新手礼包】【菜单】
            ==================
            """));
}

public sealed class NewbieGuideHandler : ICommandHandler
{
    public string Name => "新手攻略";
    public Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        Task.FromResult(CommandResult.Reply("""
            =====🆘征伐新手攻略=====
            ①【注册#名#性别】→【选择基础灵根#土系】
            ②【移动地图#1】→【历练】挂机（满12h自动结算）
            ③【升级】【潜能】【心法】
            ④【挖矿区域】【采药区域】生活技能
            ⑤【跑环】→【跑环讨伐】文字战　【图鉴#页】84地图全表
            ⑥【世界BOSS】【挑战BOSS】需对应灵根技能
            ⑦【我的装备】【秘境#地图】
            秘境探索称【秘境】，珍宝称【未鉴定的仙缘】
            ==================
            """));
}

public sealed class NewbieGiftHandler(Xiuxian.Game.Abstractions.Players.IPlayerService players) : ICommandHandler
{
    public string Name => "新手礼包";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var ok = await players.ClaimNewbieGiftAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(ok);
    }
}
