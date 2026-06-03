using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.DaoFruit;
using Xiuxian.Game.Abstractions.SpiritRoot;
using Xiuxian.Game.Content;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class SpiritRootMenuHandler(
    GameConfigStore config,
    ISpiritualRootGameplayService gameplay,
    ISpiritRootService root) : ICommandHandler
{
    public string Name => "灵根";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(config.IsSpiritualRootGameplayActive
            ? await gameplay.ShowRootAsync(context.Message.SenderWxId, ct)
            : await root.ShowSpiritRootAsync(context.Message.SenderWxId, ct));
}

public sealed class ChooseSpiritRootHandler(ISpiritRootService root) : ICommandHandler
{
    public string Name => "选择灵根";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var key = context.Args.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(key)) return CommandResult.Reply("用法：【选择灵根#jin】");
        var (ok, reply) = await root.ChooseWuxingAsync(context.Message.SenderWxId, key, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class LearnSpiritRootSkillHandler(ISpiritRootService root) : ICommandHandler
{
    public string Name => "学习灵根技能";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var key = context.Args.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(key)) return CommandResult.Reply("用法：【学习灵根技能#lieyan】");
        var (ok, reply) = await root.LearnWuxingSkillAsync(context.Message.SenderWxId, key, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ChooseVariantRootHandler(ISpiritRootService root) : ICommandHandler
{
    public string Name => "选择异灵根";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var key = context.Args.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(key)) return CommandResult.Reply("用法：【选择异灵根#lei】");
        var (ok, reply) = await root.ChooseVariantAsync(context.Message.SenderWxId, key, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class DaoFruitMenuHandler(IDaoFruitService fruit) : ICommandHandler
{
    public string Name => "道果";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await fruit.ShowDaoFruitHelpAsync(context.Message.SenderWxId, ct));
}

public sealed class OpenDaoFruitHandler(IDaoFruitService fruit) : ICommandHandler
{
    public string Name => "开启道果";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await fruit.OpenDaoFruitAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}
