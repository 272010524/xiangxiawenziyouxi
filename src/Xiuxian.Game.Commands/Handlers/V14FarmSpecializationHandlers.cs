using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Farm;
using Xiuxian.Game.Abstractions.Specialization;
using Xiuxian.Game.Core.Zhengfa;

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

public sealed class ViewSpecializationHandler(Xiuxian.Game.Abstractions.SpiritRoot.ISpiritRootService spiritRoot) : ICommandHandler
{
    public string Name => "查看变异灵根";
    public IEnumerable<string> Aliases => ["查看专精"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await spiritRoot.ShowVariantSpiritRootAsync(context.Message.SenderWxId, ct));
}

public sealed class ChooseSpecializationHandler : ICommandHandler
{
    public string Name => "选择专精";
    public Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        Task.FromResult(CommandResult.Reply("❌征伐世界以灵根为准，请【选择基础灵根#土系】或91级后【选择变异灵根#雷】"));
}

public sealed class SkillsMenuHandler(ISpecializationService spec, Xiuxian.Game.Abstractions.SpiritRoot.ISpiritRootService spiritRoot) : ICommandHandler
{
    public string Name => "技能";
    public IEnumerable<string> Aliases => ["查看技能"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var root = await spiritRoot.ShowVariantSpiritRootAsync(context.Message.SenderWxId, ct);
        if (root.Contains(ZhengfaTexts.NeedRegister, StringComparison.Ordinal))
            return CommandResult.Reply(root);
        var skills = await spec.ShowSkillsAsync(context.Message.SenderWxId, ct);
        if (skills.Contains("请先【查看专精】") || skills.Contains("专精"))
            return CommandResult.Reply(Xiuxian.Game.Core.Zhengfa.ZhengfaTexts.SkillRootMismatch);
        return CommandResult.Reply(skills);
    }
}

public sealed class LearnSkillHandler(Xiuxian.Game.Abstractions.SpiritRoot.ISpiritRootService spiritRoot) : ICommandHandler
{
    public string Name => "学习技能";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var key = context.Args.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(key)) return CommandResult.Reply("用法：【学习技能#技能名字】");
        var (ok, reply) = await spiritRoot.LearnWuxingSkillAsync(context.Message.SenderWxId, key, ct);
        if (!ok && reply.Contains("不存在"))
            return CommandResult.Reply(Xiuxian.Game.Core.Zhengfa.ZhengfaTexts.SkillRootMismatch);
        return CommandResult.Reply(reply);
    }
}
