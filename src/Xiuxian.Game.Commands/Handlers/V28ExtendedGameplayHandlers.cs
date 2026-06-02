using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Extensions;
using Xiuxian.Game.Content;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class HardMapsHandler(IGameplayExtensionService ext) : ICommandHandler
{
    public string Name => "困难地图";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var page = ctx.Args.Count > 0 && int.TryParse(ctx.Args[0], out var p) ? p : 1;
        return CommandResult.Reply(await ext.ShowHardMapsAsync(ctx.Message.SenderWxId, page, ct));
    }
}

public sealed class MoveHardMapHandler(IGameplayExtensionService ext) : ICommandHandler
{
    public string Name => "移动困难地图";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        if (!int.TryParse(ctx.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply("用法：【移动困难地图#85-112】");
        var (ok, reply) = await ext.MoveHardMapAsync(ctx.Message.SenderWxId, id, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ZodiacMenuHandler(IGameplayExtensionService ext) : ICommandHandler
{
    public string Name => "生肖";
    public IEnumerable<string> Aliases => ["守护生肖", "星座"];
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct) =>
        CommandResult.Reply(await ext.ShowZodiacAsync(ctx.Message.SenderWxId, ct));
}

public sealed class ComposeZodiacHandler(IGameplayExtensionService ext) : ICommandHandler
{
    public string Name => "合成生肖";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        if (ctx.Args.Count == 0) return CommandResult.Reply("用法：【合成生肖#rat】或【合成生肖#子鼠】");
        var (ok, reply) = await ext.ComposeZodiacAsync(ctx.Message.SenderWxId, ctx.Args[0], ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class DivineWeaponMenuHandler(IGameplayExtensionService ext) : ICommandHandler
{
    public string Name => "神兵";
    public IEnumerable<string> Aliases => ["天神兵", "魔神兵"];
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct) =>
        CommandResult.Reply(await ext.ShowDivineWeaponsAsync(ctx.Message.SenderWxId, ct));
}

public sealed class ForgeDivineWeaponHandler(IGameplayExtensionService ext) : ICommandHandler
{
    public string Name => "锻造神兵";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        if (ctx.Args.Count == 0) return CommandResult.Reply("用法：【锻造神兵#xuanyuan_jian】");
        var (ok, reply) = await ext.ForgeDivineWeaponAsync(ctx.Message.SenderWxId, ctx.Args[0], ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ExchangeTianJingHandler(IGameplayExtensionService ext) : ICommandHandler
{
    public string Name => "兑换天晶";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        if (!long.TryParse(ctx.Args.FirstOrDefault(), out var n)) return CommandResult.Reply("用法：【兑换天晶#灵晶数量】");
        var (ok, reply) = await ext.ExchangeXianYuAsync(ctx.Message.SenderWxId, "天晶", n, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ExchangeXianYuHandler(IGameplayExtensionService ext) : ICommandHandler
{
    public string Name => "兑换仙玉";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        if (!long.TryParse(ctx.Args.FirstOrDefault(), out var n)) return CommandResult.Reply("用法：【兑换仙玉#绑定天晶数】");
        var (ok, reply) = await ext.ExchangeXianYuAsync(ctx.Message.SenderWxId, "仙玉", n, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class HireTokenHandler(IGameplayExtensionService ext) : ICommandHandler
{
    public string Name => "雇佣散修令";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var (ok, reply) = await ext.UseHireTokenAsync(ctx.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class UseItemHandler(IGameplayExtensionService ext) : ICommandHandler
{
    public string Name => "使用物品";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        if (ctx.Args.Count == 0) return CommandResult.Reply("用法：【使用物品#itemKey】");
        var (ok, reply) = await ext.UseConsumableAsync(ctx.Message.SenderWxId, ctx.Args[0], ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class EnemiesHandler(IGameplayExtensionService ext) : ICommandHandler
{
    public string Name => "仇敌";
    public IEnumerable<string> Aliases => ["仇敌榜"];
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct) =>
        CommandResult.Reply(await ext.ShowEnemiesAsync(ctx.Message.SenderWxId, ct));
}

public sealed class ChaseHandler(IGameplayExtensionService ext) : ICommandHandler
{
    public string Name => "追杀";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        if (!long.TryParse(ctx.Args.FirstOrDefault(), out var uid))
            return CommandResult.Reply("用法：【追杀#UID】");
        var (ok, reply) = await ext.ChaseEnemyAsync(ctx.Message.SenderWxId, uid, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class NameCardHandler(IGameplayExtensionService ext) : ICommandHandler
{
    public string Name => "名片";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        long? uid = long.TryParse(ctx.Args.FirstOrDefault(), out var u) ? u : null;
        return CommandResult.Reply(await ext.ShowNameCardAsync(ctx.Message.SenderWxId, uid, ct));
    }
}

public sealed class GomokuHandler(IGameplayExtensionService ext) : ICommandHandler
{
    public string Name => "五子棋";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var move = ctx.Args.Count > 0 ? string.Join(",", ctx.Args) : "重新开始";
        var (ok, reply) = await ext.PlayGomokuAsync(ctx.Message.SenderWxId, move, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ImageSignInHandler(IGameplayExtensionService ext) : ICommandHandler
{
    public string Name => "图片签到";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var (ok, reply) = await ext.SignInImageAsync(ctx.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ReloadGameConfigHandler(GameConfigStore config) : ICommandHandler
{
    public string Name => "重载配置";
    public IEnumerable<string> Aliases => ["热更配置"];
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        await config.ReloadAsync(ct);
        return CommandResult.Reply("✅已重新加载 data/assets/game/*.json（GM/运维）");
    }
}
