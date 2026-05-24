using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Farm;
using Xiuxian.Game.Abstractions.Specialization;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class FarmMenuHandler(IFarmService farm) : ICommandHandler
{
    public string Name => "种植";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (context.Args.Count >= 2 && int.TryParse(context.Args[0], out var slot))
        {
            var (ok, reply) = await farm.PlantAsync(context.Message.SenderWxId, slot, context.Args[1], ct);
            return CommandResult.Reply(reply);
        }
        return CommandResult.Reply(await farm.ShowFarmAsync(context.Message.SenderWxId, ct));
    }
}

public sealed class HarvestFarmHandler(IFarmService farm) : ICommandHandler
{
    public string Name => "一键收获";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await farm.HarvestAllAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ClaimSeedsHandler(IFarmService farm) : ICommandHandler
{
    public string Name => "领取种子";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await farm.ClaimDailySeedsAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ViewSpecializationHandler(ISpecializationService spec) : ICommandHandler
{
    public string Name => "查看专精";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await spec.ShowSpecializationAsync(context.Message.SenderWxId, ct));
}

public sealed class ChooseSpecializationHandler(ISpecializationService spec) : ICommandHandler
{
    public string Name => "选择专精";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var key = context.Args.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(key)) return CommandResult.Reply("用法：【选择专精#key】");
        var (ok, reply) = await spec.ChooseSpecAsync(context.Message.SenderWxId, key, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class SkillsMenuHandler(ISpecializationService spec) : ICommandHandler
{
    public string Name => "技能";
    public IEnumerable<string> Aliases => ["查看技能"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await spec.ShowSkillsAsync(context.Message.SenderWxId, ct));
}

public sealed class LearnSkillHandler(ISpecializationService spec) : ICommandHandler
{
    public string Name => "学习技能";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var key = context.Args.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(key)) return CommandResult.Reply("用法：【学习技能#key】");
        var (ok, reply) = await spec.LearnSkillAsync(context.Message.SenderWxId, key, ct);
        return CommandResult.Reply(reply);
    }
}
