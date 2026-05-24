using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.NascentSoul;
using Xiuxian.Game.Abstractions.Potential;
using Xiuxian.Game.Abstractions.Pvp;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class PotentialCommandHandler(IPotentialService potential) : ICommandHandler
{
    public string Name => "潜能";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await potential.ShowPotentialAsync(context.Message.SenderWxId, ct));
}

public sealed class PotentialHelpCommandHandler(IPotentialService potential) : ICommandHandler
{
    public string Name => "潜能详解";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await potential.ShowPotentialHelpAsync(ct));
}

public sealed class PotentialRespecCommandHandler(IPotentialService potential) : ICommandHandler
{
    public string Name => "潜能洗点";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await potential.RespecAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public abstract class AllocatePotentialHandlerBase(IPotentialService potential, string stat, string commandName) : ICommandHandler
{
    public string Name => commandName;
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var n))
            return CommandResult.Reply($"用法：【{commandName}#数值】");
        var (ok, reply) = await potential.AllocateAsync(context.Message.SenderWxId, stat, n, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class AllocateConstitutionHandler(IPotentialService p) : AllocatePotentialHandlerBase(p, "体质", "分配体质");
public sealed class AllocateStrengthHandler(IPotentialService p) : AllocatePotentialHandlerBase(p, "力量", "分配力量");
public sealed class AllocateEnduranceHandler(IPotentialService p) : AllocatePotentialHandlerBase(p, "耐力", "分配耐力");
public sealed class AllocateAgilityHandler(IPotentialService p) : AllocatePotentialHandlerBase(p, "敏捷", "分配敏捷");

public sealed class NascentSoulCommandHandler(INascentSoulService nascent) : ICommandHandler
{
    public string Name => "元婴";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await nascent.ShowNascentSoulAsync(context.Message.SenderWxId, ct));
}

public sealed class NascentLevelUpHandler(INascentSoulService nascent) : ICommandHandler
{
    public string Name => "元婴升级";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await nascent.LevelUpNascentAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class NascentRefineHandler(INascentSoulService nascent) : ICommandHandler
{
    public string Name => "元婴凝练";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await nascent.RefineRealmAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ExploreCommandHandler(INascentSoulService nascent) : ICommandHandler
{
    public string Name => "探索";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var mapId))
            mapId = 0;
        if (mapId <= 0) return CommandResult.Reply("用法：【探索#地图编号】");
        var (ok, reply) = await nascent.ExploreAsync(context.Message.SenderWxId, mapId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class XianYuanCommandHandler(INascentSoulService nascent) : ICommandHandler
{
    public string Name => "仙缘";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await nascent.ShowXianYuanAsync(context.Message.SenderWxId, ct));
}

public sealed class IdentifyXianYuanHandler(INascentSoulService nascent) : ICommandHandler
{
    public string Name => "鉴定仙缘";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await nascent.IdentifyXianYuanAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class QueryRedNameHandler(IPvpService pvp) : ICommandHandler
{
    public string Name => "查红名";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await pvp.QueryRedNamesAsync(ct));
}

public sealed class MyRedNameHandler(IPvpService pvp) : ICommandHandler
{
    public string Name => "红名";
    public IEnumerable<string> Aliases => ["我的红名"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await pvp.CheckMyRedNameAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class UsePardonHandler(IPvpService pvp) : ICommandHandler
{
    public string Name => "使用赦免令";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await pvp.UsePardonAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}
