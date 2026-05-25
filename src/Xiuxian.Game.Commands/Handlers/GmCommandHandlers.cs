using Microsoft.EntityFrameworkCore;
using System.Text;
using Xiuxian.Game.Abstractions.Admin;
using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class GmHelpCommandHandler(XiuxianDbContext db, IPlayerAdminService admin) : ICommandHandler
{
    public string Name => "GM菜单";
    public IEnumerable<string> Aliases => ["GM帮助"];

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var deny = await GmGuard.RequireGmAsync(db, context, cancellationToken);
        if (deny is not null) return deny;

        var samples = admin.GetAllItemDefinitions().Take(6)
            .Select(x => x.Key)
            .ToList();
        var sampleText = samples.Count > 0 ? string.Join("、", samples) : "lingcao";

        return CommandResult.Reply($"""
            =====🛡️GM 指令（对自己生效）=====
            【GM设置等级#120】或【GM等级#120】
            【GM发物品#物品key#数量】
            【GM全物品#每种数量】默认 99
            【GM灵石#数量】【GM修为#数量】
            【GM物品表】查看全部物品 key
            示例：【GM发物品#{samples.FirstOrDefault() ?? "lingcao"}#999】
            常用 key：{sampleText}
            ==================
            """);
    }
}

public sealed class GmSetLevelCommandHandler(XiuxianDbContext db, IPlayerAdminService admin) : ICommandHandler
{
    public string Name => "GM设置等级";
    public IEnumerable<string> Aliases => ["GM升级", "GM等级"];

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var deny = await GmGuard.RequireGmAsync(db, context, cancellationToken);
        if (deny is not null) return deny;
        if (context.Args.Count < 1 || !int.TryParse(context.Args[0], out var level))
            return CommandResult.Reply("用法：【GM设置等级#等级】例：【GM设置等级#120】");
        var (_, msg) = await admin.SetLevelAsync(context.Message.SenderWxId, level, cancellationToken);
        return CommandResult.Reply(msg);
    }
}

public sealed class GmGrantItemCommandHandler(XiuxianDbContext db, IPlayerAdminService admin) : ICommandHandler
{
    public string Name => "GM发物品";
    public IEnumerable<string> Aliases => ["GM物品"];

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var deny = await GmGuard.RequireGmAsync(db, context, cancellationToken);
        if (deny is not null) return deny;
        if (context.Args.Count < 2 || !int.TryParse(context.Args[1], out var count))
            return CommandResult.Reply("用法：【GM发物品#物品key#数量】例：【GM发物品#lingcao#999】");
        var (_, msg) = await admin.GrantItemAsync(context.Message.SenderWxId, context.Args[0], count, cancellationToken);
        return CommandResult.Reply(msg);
    }
}

public sealed class GmGrantAllItemsCommandHandler(XiuxianDbContext db, IPlayerAdminService admin) : ICommandHandler
{
    public string Name => "GM全物品";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var deny = await GmGuard.RequireGmAsync(db, context, cancellationToken);
        if (deny is not null) return deny;
        var count = 99;
        if (context.Args.Count >= 1 && int.TryParse(context.Args[0], out var n) && n > 0)
            count = n;
        var (_, msg) = await admin.GrantAllItemsAsync(context.Message.SenderWxId, count, cancellationToken);
        return CommandResult.Reply(msg);
    }
}

public sealed class GmSpiritStonesCommandHandler(XiuxianDbContext db, IPlayerAdminService admin) : ICommandHandler
{
    public string Name => "GM灵石";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var deny = await GmGuard.RequireGmAsync(db, context, cancellationToken);
        if (deny is not null) return deny;
        if (context.Args.Count < 1 || !long.TryParse(context.Args[0], out var amount))
            return CommandResult.Reply("用法：【GM灵石#数量】例：【GM灵石#99999】");
        var (_, msg) = await admin.AddSpiritStonesAsync(context.Message.SenderWxId, amount, cancellationToken);
        return CommandResult.Reply(msg);
    }
}

public sealed class GmCultivationCommandHandler(XiuxianDbContext db, IPlayerAdminService admin) : ICommandHandler
{
    public string Name => "GM修为";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var deny = await GmGuard.RequireGmAsync(db, context, cancellationToken);
        if (deny is not null) return deny;
        if (context.Args.Count < 1 || !long.TryParse(context.Args[0], out var amount))
            return CommandResult.Reply("用法：【GM修为#数量】例：【GM修为#50000】");
        var (_, msg) = await admin.AddCultivationAsync(context.Message.SenderWxId, amount, cancellationToken);
        return CommandResult.Reply(msg);
    }
}

public sealed class GmItemListCommandHandler(XiuxianDbContext db, IPlayerAdminService admin) : ICommandHandler
{
    public string Name => "GM物品表";
    public IEnumerable<string> Aliases => ["GM物品列表"];

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var deny = await GmGuard.RequireGmAsync(db, context, cancellationToken);
        if (deny is not null) return deny;

        var items = admin.GetAllItemDefinitions();
        var sb = new StringBuilder();
        sb.AppendLine("===== GM 物品 key =====");
        foreach (var (key, name) in items)
            sb.AppendLine($"{name} → {key}");
        sb.AppendLine("发物品：【GM发物品#key#数量】");
        sb.AppendLine("======================");
        return CommandResult.Reply(sb.ToString());
    }
}

internal static class GmGuard
{
    public static async Task<CommandResult?> RequireGmAsync(
        XiuxianDbContext db, CommandContext context, CancellationToken cancellationToken)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == context.Message.SenderWxId, cancellationToken);
        if (p is null) return CommandResult.Reply("请先【注册】。");
        if (!PlayerFlagsHelper.IsGm(p))
            return CommandResult.Reply("无 GM 权限。请管理员在电脑后台「成员」页选中你并点「设为/取消 GM」。");
        return null;
    }
}
