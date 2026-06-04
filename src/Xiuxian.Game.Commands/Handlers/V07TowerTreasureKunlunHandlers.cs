using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Kunlun;
using Xiuxian.Game.Abstractions.Tower;
using Xiuxian.Game.Abstractions.Treasures;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class TowerCommandHandler(ITowerService tower) : ICommandHandler
{
    public string Name => "镇倭塔";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await tower.ShowTowerAsync(context.Message.SenderWxId, ct));
}

public sealed class ChallengeTowerHandler(ITowerService tower) : ICommandHandler
{
    public string Name => "挑战镇倭塔";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await tower.ChallengeAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class SweepTowerHandler(ITowerService tower) : ICommandHandler
{
    public string Name => "扫荡镇倭塔";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await tower.SweepAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ViewTowerBossHandler(ITowerService tower) : ICommandHandler
{
    public string Name => "查看妖兽属性";
    public IEnumerable<string> Aliases => ["查看镇倭塔属性"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await tower.ShowNextBossAsync(context.Message.SenderWxId, ct));
}

public sealed class FastChallengeTowerHandler(ITowerService tower) : ICommandHandler
{
    public string Name => "快速挑战镇倭塔";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await tower.FastChallengeAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class TowerReplayHandler(ITowerService tower) : ICommandHandler
{
    public string Name => "镇倭塔战斗过程";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await tower.ShowLastReplayAsync(context.Message.SenderWxId, ct));
}

public sealed class TreasureCommandHandler(ITreasureService treasures) : ICommandHandler
{
    public string Name => "法宝";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await treasures.ShowTreasuresAsync(context.Message.SenderWxId, ct));
}

public sealed class TreasureBagHandler(ITreasureService treasures) : ICommandHandler
{
    public string Name => "法宝背包";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await treasures.ShowBagAsync(context.Message.SenderWxId, ct));
}

public sealed class EquipTreasureHandler(ITreasureService treasures) : ICommandHandler
{
    public string Name => "装备法宝";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (context.Args.Count < 2 ||
            !int.TryParse(context.Args[0], out var slot) ||
            !int.TryParse(context.Args[1], out var bag))
            return CommandResult.Reply("用法：【装备法宝#槽位#背包序号】");
        var (ok, reply) = await treasures.EquipAsync(context.Message.SenderWxId, slot, bag, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class UpgradeTreasureHandler(ITreasureService treasures) : ICommandHandler
{
    public string Name => "法宝升级";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var slot))
            return CommandResult.Reply("用法：【法宝升级#槽位】");
        var (ok, reply) = await treasures.UpgradeAsync(context.Message.SenderWxId, slot, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class BenmingTreasureHandler(ITreasureService treasures) : ICommandHandler
{
    public string Name => "本命法宝";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var slot))
            return CommandResult.Reply("用法：【本命法宝#槽位】");
        var (ok, reply) = await treasures.SetBenmingAsync(context.Message.SenderWxId, slot, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class TreasureIntroHandler : ICommandHandler
{
    public string Name => "法宝介绍";
    public Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        Task.FromResult(CommandResult.Reply("""
            法宝4槽，升级+5%基础属性，本命+50%。
            镇倭塔每5层掉阵盘碎片，昆仑山🪶兑换材料。
            """));
}

public sealed class KunlunCommandHandler(IKunlunService kunlun) : ICommandHandler
{
    public string Name => "昆仑山";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await kunlun.ShowKunlunAsync(context.Message.SenderWxId, ct));
}

public sealed class KunlunDonateHandler(IKunlunService kunlun) : ICommandHandler
{
    public string Name => "昆仑山捐献";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var units))
            return CommandResult.Reply("用法：【昆仑山捐献#倍数】");
        var (ok, reply) = await kunlun.DonateCrystalsAsync(context.Message.SenderWxId, units, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class KunlunExchangeHandler(IKunlunService kunlun) : ICommandHandler
{
    public string Name => "昆仑山兑换";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply("用法：【昆仑山兑换#编号】");
        var count = context.Args.Count > 1 && int.TryParse(context.Args[1], out var c) ? c : 1;
        var (ok, reply) = await kunlun.ExchangeAsync(context.Message.SenderWxId, id, count, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class KunlunCultivateHandler(IKunlunService kunlun) : ICommandHandler
{
    public string Name => "修炼";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var hours))
            return CommandResult.Reply("用法：【修炼#小时】须先【移动修炼室】，1-24小时");
        var (ok, reply) = await kunlun.CultivateAsync(context.Message.SenderWxId, hours, ct);
        return CommandResult.Reply(reply);
    }
}
