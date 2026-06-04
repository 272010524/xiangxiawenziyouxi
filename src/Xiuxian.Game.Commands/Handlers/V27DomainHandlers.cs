using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Core.Domain;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class DomainQueryHandler(DomainGameplayService domain) : ICommandHandler
{
    public string Name => "领域查询";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await domain.ShowDomainQueryAsync(context.Message.SenderWxId, ct));
}

public sealed class DomainSelectHandler(DomainGameplayService domain) : ICommandHandler
{
    public string Name => "领域选择";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var arg = context.Args.FirstOrDefault();
        if (!int.TryParse(arg, out var id) || id <= 0)
            return CommandResult.Reply("用法：【领域选择#编号】");
        var (ok, reply) = await domain.SelectDomainAsync(context.Message.SenderWxId, id, ct);
        return CommandResult.Reply(reply);
    }
}
