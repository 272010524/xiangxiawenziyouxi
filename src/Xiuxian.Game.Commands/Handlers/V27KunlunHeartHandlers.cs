using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Core.Domain;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class KunlunHeartMenuHandler(KunlunHeartMethodService svc) : ICommandHandler
{
    public string Name => "昆仑心法";
    public IEnumerable<string> Aliases => ["查看昆仑心法"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await svc.ShowAsync(context.Message.SenderWxId, ct));
}

public sealed class UpgradeYuanChuHandler(KunlunHeartMethodService svc) : ICommandHandler
{
    public string Name => "升级源初经";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await svc.UpgradeAsync(context.Message.SenderWxId, "yuan_chu_wu_shang", ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class UpgradeShenMoHandler(KunlunHeartMethodService svc) : ICommandHandler
{
    public string Name => "升级神魔经";
    public IEnumerable<string> Aliases => ["升级神魔观想法"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await svc.UpgradeAsync(context.Message.SenderWxId, "shen_mo_guan_xiang", ct);
        return CommandResult.Reply(reply);
    }
}
