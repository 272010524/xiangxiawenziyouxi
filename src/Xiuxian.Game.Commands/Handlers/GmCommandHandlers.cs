using System.Text;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Admin;
using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.LifeSkills;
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
        var samples = admin.GetAllItemDefinitions().Take(6).Select(x => x.Key).ToList();
        return CommandResult.Reply($"""
            =====🛡️GM 指令（对自己生效）=====
            【GM设置等级#120】或【GM等级#120】
            【GM发物品#物品key#数量】
            【GM全物品#每种数量】默认 99
            【GM灵石#数量】【GM修为#数量】
            【GM生活技能#采药#100】
            【GM#采药#1小时40分】【GM#挖矿#12小时】
            【GM物品表】查看全部物品 key
            示例：【GM发物品#{samples.FirstOrDefault() ?? "lingcao"}#999】
            常用 key：{string.Join("、", samples)}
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
    public IEnumerable<string> Aliases => ["GM物品", "GM种子"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var deny = await GmGuard.RequireGmAsync(db, context, cancellationToken);
        if (deny is not null) return deny;
        if (context.Args.Count < 2 || !int.TryParse(context.Args[1], out var count))
            return CommandResult.Reply("用法：【GM发物品#物品key#数量】例：【GM发物品#lingcao#999】");
        var key = NormalizeItemKey(context.Args[0]);
        var (_, msg) = await admin.GrantItemAsync(context.Message.SenderWxId, key, count, cancellationToken);
        return CommandResult.Reply(msg);
    }

    private static string NormalizeItemKey(string key) => key switch
    {
        "修为大" => "seed_cult_big",
        "修为种子" => "seed_cult",
        "感悟大" => "seed_insight_big",
        "感悟种子" => "seed_insight",
        "灵石大" => "seed_stone_big",
        "灵石种子" => "seed_stone",
        "洗练石" => "xilian_shi",
        "附灵符" => "fuling_fu",
        "仙阶符" => "xianjie_fu",
        _ => key
    };
}

public sealed class GmGrantAllItemsCommandHandler(XiuxianDbContext db, IPlayerAdminService admin) : ICommandHandler
{
    public string Name => "GM全物品";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var deny = await GmGuard.RequireGmAsync(db, context, cancellationToken);
        if (deny is not null) return deny;
        var count = 99;
        if (context.Args.Count >= 1 && int.TryParse(context.Args[0], out var n) && n > 0) count = n;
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
        var sb = new StringBuilder();
        sb.AppendLine("===== GM 物品 key =====");
        foreach (var (key, name) in admin.GetAllItemDefinitions())
            sb.AppendLine($"{name} -> {key}");
        sb.AppendLine("发物品：【GM发物品#key#数量】");
        sb.AppendLine("======================");
        return CommandResult.Reply(sb.ToString());
    }
}

public sealed class GmLifeSkillCommandHandler(XiuxianDbContext db, ILifeSkillService life) : ICommandHandler
{
    public string Name => "GM生活技能";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var deny = await GmGuard.RequireGmAsync(db, context, cancellationToken);
        if (deny is not null) return deny;
        if (context.Args.Count < 2 || !int.TryParse(context.Args[1], out var level))
            return CommandResult.Reply("用法：【GM生活技能#采药#100】");
        var (_, reply) = await life.GmSetLifeSkillAsync(context.Message.SenderWxId, context.Args[0], level, cancellationToken);
        return CommandResult.Reply(reply);
    }
}

public sealed class GmGatherTimeCommandHandler(XiuxianDbContext db, ILifeSkillService life) : ICommandHandler
{
    public string Name => "GM";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var deny = await GmGuard.RequireGmAsync(db, context, cancellationToken);
        if (deny is not null) return deny;
        if (context.Args.Count < 2) return CommandResult.Reply("用法：【GM#采药#1小时40分】");
        var type = context.Args[0];
        var elapsed = ParseDuration(context.Args[1]);
        var (_, reply) = await life.GmSetGatherStartedAsync(context.Message.SenderWxId, type, elapsed, cancellationToken);
        return CommandResult.Reply(reply);
    }

    private static TimeSpan ParseDuration(string text)
    {
        var hours = 0;
        var minutes = 0;
        var hIdx = text.IndexOf("小时", StringComparison.Ordinal);
        if (hIdx < 0) hIdx = text.IndexOf('时');
        if (hIdx >= 0) int.TryParse(text[..hIdx], out hours);
        var mIdx = text.IndexOf('分');
        if (mIdx >= 0)
        {
            var start = hIdx >= 0 ? hIdx + (text.Contains("小时") ? 2 : 1) : 0;
            int.TryParse(text[start..mIdx], out minutes);
        }
        if (hours == 0 && minutes == 0 && int.TryParse(text, out var raw)) hours = raw;
        return TimeSpan.FromMinutes(Math.Max(1, hours * 60 + minutes));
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
