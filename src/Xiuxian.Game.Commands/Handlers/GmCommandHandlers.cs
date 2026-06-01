using System.Text;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Admin;
using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Farm;
using Xiuxian.Game.Abstractions.Gm;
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
            =====🛠️GM 指令（仅对自己生效）====
            【GM等级#120】直接重置等级与属性
            【GM发物品#物品key#数量】发放指定物品
            【GM#完整道具名称】按道具全称发放 1 个
            【GM全物品#每种数量】默认 99
            【GM灵石#数量】【GM修为#数量】
            【GM生活技能#采药#100】
            【GM重新加成采药/挖矿/锻造/炼丹】
            【GM采药#编号#小时数】【GM挖矿#编号#小时数】
            【GM种植#编号#小时数】【GM历练#数值】
            【GM物品表】查看全部物品 key
            示例：【GM发物品#{samples.FirstOrDefault() ?? "lingcao"}#999】
            常用 key：{string.Join("、", samples)}
            ==================
            """);
    }
}

public sealed class GmSetLevelCommandHandler(XiuxianDbContext db, IGmOpsService gm) : ICommandHandler
{
    public string Name => "GM设置等级";
    public IEnumerable<string> Aliases => ["GM升级", "GM等级"];

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var deny = await GmGuard.RequireGmAsync(db, context, cancellationToken);
        if (deny is not null) return deny;
        if (context.Args.Count >= 3 && context.Args[1] == "设置" && int.TryParse(context.Args[2], out var targetLv))
        {
            var (_, msg) = await gm.SetLevelForTargetAsync(context.Message.SenderWxId, context.Args[0], targetLv, cancellationToken);
            return CommandResult.Reply(msg);
        }
        if (context.Args.Count < 1 || !int.TryParse(context.Args[0], out var level))
            return CommandResult.Reply("用法：【GM等级#120】或【GM等级#玩家#设置#120】");
        var (_, selfMsg) = await gm.SetLevelForTargetAsync(context.Message.SenderWxId, "自己", level, cancellationToken);
        return CommandResult.Reply(selfMsg);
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

    internal static string NormalizeItemKey(string key) => key.Trim() switch
    {
        "修为大" or "修为种子大" => "seed_cult_big",
        "修为种子" => "seed_cult",
        "感悟大" or "感悟种子大" => "seed_insight_big",
        "感悟种子" => "seed_insight",
        "灵石大" or "灵石种子大" => "seed_stone_big",
        "灵石种子" => "seed_stone",
        "洗练石" => "xilian_shi",
        "附灵符" => "fuling_fu",
        "仙阶符" => "xianjie_fu",
        _ => key.Trim()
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

public sealed class GmCultivationCommandHandler(XiuxianDbContext db, IGmOpsService gm) : ICommandHandler
{
    public string Name => "GM修为";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var deny = await GmGuard.RequireGmAsync(db, context, cancellationToken);
        if (deny is not null) return deny;
        if (context.Args.Count >= 3 && long.TryParse(context.Args[2], out var val))
        {
            var (_, msg) = await gm.SetCultivationAsync(context.Message.SenderWxId, context.Args[0], context.Args[1], val, cancellationToken);
            return CommandResult.Reply(msg);
        }
        if (context.Args.Count < 1 || !long.TryParse(context.Args[0], out var amount))
            return CommandResult.Reply("用法：【GM修为#数量】或【GM修为#玩家#增加#数量】");
        var (_, selfMsg) = await gm.SetCultivationAsync(context.Message.SenderWxId, "自己", "增加", amount, cancellationToken);
        return CommandResult.Reply(selfMsg);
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

public sealed class GmLifeSkillCommandHandler(XiuxianDbContext db, IGmOpsService gm) : ICommandHandler
{
    public string Name => "GM生活技能";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var deny = await GmGuard.RequireGmAsync(db, context, cancellationToken);
        if (deny is not null) return deny;
        if (context.Args.Count >= 4 && int.TryParse(context.Args[3], out var val))
        {
            var (_, reply) = await gm.AdjustLifeSkillAsync(context.Message.SenderWxId, context.Args[0], context.Args[1], context.Args[2], val, cancellationToken);
            return CommandResult.Reply(reply);
        }
        if (context.Args.Count < 2 || !int.TryParse(context.Args[1], out var level))
            return CommandResult.Reply("用法：【GM生活技能#采药#100】或【GM生活技能#玩家#采药#设置#100】");
        var (_, selfReply) = await gm.AdjustLifeSkillAsync(context.Message.SenderWxId, "自己", context.Args[0], "设置", level, cancellationToken);
        return CommandResult.Reply(selfReply);
    }
}

public sealed class GmGatherTimeCommandHandler(XiuxianDbContext db, ILifeSkillService life, IPlayerAdminService admin) : ICommandHandler
{
    public string Name => "GM";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var deny = await GmGuard.RequireGmAsync(db, context, cancellationToken);
        if (deny is not null) return deny;

        if (context.Args.Count == 1)
        {
            var itemName = context.Args[0].Trim();
            var item = admin.GetAllItemDefinitions()
                .FirstOrDefault(x => x.Name == itemName || x.Key.Equals(itemName, StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrEmpty(item.Key))
            {
                var (_, msg) = await admin.GrantItemAsync(context.Message.SenderWxId, item.Key, 1, cancellationToken);
                return CommandResult.Reply(msg);
            }
        }

        if (context.Args.Count < 2)
            return CommandResult.Reply("用法：【GM#采药#1小时40分】或【GM#完整道具名称】");
        var elapsed = ParseDuration(context.Args[1]);
        var (_, reply) = await life.GmSetGatherStartedAsync(context.Message.SenderWxId, context.Args[0], elapsed, cancellationToken);
        return CommandResult.Reply(reply);
    }

    internal static TimeSpan ParseDuration(string text)
    {
        var clean = text.Trim();
        var hours = 0;
        var minutes = 0;
        var hIdx = clean.IndexOf("小时", StringComparison.Ordinal);
        var hWidth = 2;
        if (hIdx < 0)
        {
            hIdx = clean.IndexOf('时');
            hWidth = 1;
        }
        if (hIdx >= 0) int.TryParse(clean[..hIdx], out hours);
        var mIdx = clean.IndexOf('分');
        if (mIdx >= 0)
        {
            var start = hIdx >= 0 ? hIdx + hWidth : 0;
            int.TryParse(clean[start..mIdx], out minutes);
        }
        if (hours == 0 && minutes == 0 && int.TryParse(clean, out var raw)) hours = raw;
        return TimeSpan.FromMinutes(Math.Max(1, hours * 60 + minutes));
    }
}

public sealed class GmHerbInstantCommandHandler(XiuxianDbContext db, ILifeSkillService life) : ICommandHandler
{
    public string Name => "GM采药";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var deny = await GmGuard.RequireGmAsync(db, context, cancellationToken);
        if (deny is not null) return deny;
        if (context.Args.Count < 2 || !int.TryParse(context.Args[0], out var slot) || !int.TryParse(context.Args[1], out var hours))
            return CommandResult.Reply("用法：【GM采药#编号#小时数】");
        var (_, reply) = await life.GmGatherInstantAsync(context.Message.SenderWxId, "采药", slot, hours, cancellationToken);
        return CommandResult.Reply(reply);
    }
}

public sealed class GmMineInstantCommandHandler(XiuxianDbContext db, ILifeSkillService life) : ICommandHandler
{
    public string Name => "GM挖矿";
    public IEnumerable<string> Aliases => ["GM采矿"];

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var deny = await GmGuard.RequireGmAsync(db, context, cancellationToken);
        if (deny is not null) return deny;
        if (context.Args.Count < 2 || !int.TryParse(context.Args[0], out var slot) || !int.TryParse(context.Args[1], out var hours))
            return CommandResult.Reply("用法：【GM挖矿#编号#小时数】");
        var (_, reply) = await life.GmGatherInstantAsync(context.Message.SenderWxId, "挖矿", slot, hours, cancellationToken);
        return CommandResult.Reply(reply);
    }
}

public sealed class GmFarmInstantCommandHandler(XiuxianDbContext db, IFarmService farm) : ICommandHandler
{
    public string Name => "GM种植";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var deny = await GmGuard.RequireGmAsync(db, context, cancellationToken);
        if (deny is not null) return deny;
        if (context.Args.Count < 2 || !int.TryParse(context.Args[0], out var slot) || !int.TryParse(context.Args[1], out var hours))
            return CommandResult.Reply("用法：【GM种植#编号#小时数】");
        var (_, reply) = await farm.GmAcceleratePlotAsync(context.Message.SenderWxId, slot, hours, cancellationToken);
        return CommandResult.Reply(reply);
    }
}

public sealed class GmLilianQuickCommandHandler(XiuxianDbContext db, IPlayerAdminService admin) : ICommandHandler
{
    public string Name => "GM历练";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var deny = await GmGuard.RequireGmAsync(db, context, cancellationToken);
        if (deny is not null) return deny;
        var amount = 1_000_000L;
        if (context.Args.Count >= 1 && long.TryParse(context.Args[0], out var n) && n > 0) amount = n;
        var (_, msg) = await admin.AddCultivationAsync(context.Message.SenderWxId, amount, cancellationToken);
        return CommandResult.Reply($"✅GM历练速成完成\n{msg}");
    }
}

public abstract class GmResetLifeSkillBonusHandler(
    XiuxianDbContext db,
    ILifeSkillService life,
    string skillName,
    string commandName) : ICommandHandler
{
    public string Name => commandName;

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var deny = await GmGuard.RequireGmAsync(db, context, cancellationToken);
        if (deny is not null) return deny;
        var (_, reply) = await life.GmSetLifeSkillAsync(context.Message.SenderWxId, skillName, 1, cancellationToken);
        return CommandResult.Reply($"✅已重新加成{skillName}\n{reply}");
    }
}

public sealed class GmResetHerbBonusHandler(XiuxianDbContext db, ILifeSkillService life)
    : GmResetLifeSkillBonusHandler(db, life, "采药", "GM重新加成采药");

public sealed class GmResetMineBonusHandler(XiuxianDbContext db, ILifeSkillService life)
    : GmResetLifeSkillBonusHandler(db, life, "挖矿", "GM重新加成挖矿");

public sealed class GmResetForgeBonusHandler(XiuxianDbContext db, ILifeSkillService life)
    : GmResetLifeSkillBonusHandler(db, life, "锻造", "GM重新加成锻造");

public sealed class GmResetAlchemyBonusHandler(XiuxianDbContext db, ILifeSkillService life)
    : GmResetLifeSkillBonusHandler(db, life, "炼丹", "GM重新加成炼丹");

internal static class GmGuard
{
    public static async Task<CommandResult?> RequireGmAsync(
        XiuxianDbContext db,
        CommandContext context,
        CancellationToken cancellationToken)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == context.Message.SenderWxId, cancellationToken);
        if (p is null) return CommandResult.Reply("请先【注册】。");
        if (!PlayerFlagsHelper.IsGm(p))
            return CommandResult.Reply("❌无 GM 权限。请管理员在电脑后台成员页设置 GM。");
        return null;
    }
}
