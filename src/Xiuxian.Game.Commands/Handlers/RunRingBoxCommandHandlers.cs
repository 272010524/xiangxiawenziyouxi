using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.RunRing;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class RunRingBoxHomeHandler(IRunRingBoxService boxes) : ICommandHandler
{
    public string Name => "跑环宝盒";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct) =>
        CommandResult.Reply(await boxes.ShowBoxHomeAsync(ctx.Message.SenderWxId, ct));
}

public sealed class OpenQiankunBoxHandler(IRunRingBoxService boxes) : ICommandHandler
{
    public string Name => "使用乾坤宝盒";
    public IEnumerable<string> Aliases => ["使用乾坤宝盒#数量"];
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var count = ParseCount(ctx);
        var (ok, reply) = await boxes.OpenQiankunBoxAsync(ctx.Message.SenderWxId, count, ct);
        return CommandResult.Reply(reply);
    }

    private static int ParseCount(CommandContext ctx) =>
        TryParseCount(ctx, out var n) ? n : 1;

    private static bool TryParseCount(CommandContext ctx, out int n)
    {
        n = 0;
        if (ctx.Args.Count > 0 && int.TryParse(ctx.Args[0], out n)) return n > 0;
        var hash = ctx.CommandName.IndexOf('#');
        if (hash >= 0 && int.TryParse(ctx.CommandName[(hash + 1)..], out n)) return n > 0;
        return false;
    }
}

public sealed class OpenHongmengBoxHandler(IRunRingBoxService boxes) : ICommandHandler
{
    public string Name => "使用鸿蒙宝盒";
    public IEnumerable<string> Aliases => ["使用鸿蒙宝盒#数量"];
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var count = ParseCount(ctx);
        var (ok, reply) = await boxes.OpenHongmengBoxAsync(ctx.Message.SenderWxId, count, ct);
        return CommandResult.Reply(reply);
    }

    private static int ParseCount(CommandContext ctx) =>
        TryParseCount(ctx, out var n) ? n : 1;

    private static bool TryParseCount(CommandContext ctx, out int n)
    {
        n = 0;
        if (ctx.Args.Count > 0 && int.TryParse(ctx.Args[0], out n)) return n > 0;
        var hash = ctx.CommandName.IndexOf('#');
        if (hash >= 0 && int.TryParse(ctx.CommandName[(hash + 1)..], out n)) return n > 0;
        return false;
    }
}

public sealed class UseHongmengXianqiHandler(IRunRingBoxService boxes) : ICommandHandler
{
    public string Name => "使用鸿蒙仙气";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var (ok, reply) = await boxes.UseHongmengXianqiAsync(ctx.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}
