using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Players;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.Zhengfa;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class LianliCommandHandler(IPlayerService players) : ICommandHandler
{
    public string Name => "历练";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var (_, reply) = await players.StartAfkAsync(context.Message.SenderWxId, "历练", null, cancellationToken);
        return CommandResult.Reply(reply ?? "失败");
    }
}

public sealed class EndLianliCommandHandler(IPlayerService players) : ICommandHandler
{
    public string Name => "结束历练";
    public IEnumerable<string> Aliases => ["止历练"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var (_, reply) = await players.EndAfkAsync(context.Message.SenderWxId, cancellationToken);
        return CommandResult.Reply(reply ?? "失败");
    }
}

public sealed class MoveCaveCommandHandler(XiuxianDbContext db) : ICommandHandler
{
    public string Name => "移动洞府";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == context.Message.SenderWxId, cancellationToken);
        if (p is null) return CommandResult.Reply(ZhengfaTexts.NeedRegister);
        if (!string.IsNullOrEmpty(p.AfkType))
            return CommandResult.Reply($"@{p.NickName ?? p.Id.ToString()}\n❌请先结束{p.AfkType}状态");
        p.CurrentMapId = -100;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return CommandResult.Reply($"""
            @{p.NickName ?? p.Id.ToString()}
            🗺成功进入【洞府】
            🧘‍♂可以发送【打坐】进行挂机
            👩‍❤‍💋‍👨结缘后可以【@道侣 邀请打坐】进行双人打坐
            """);
    }
}

public sealed class DazuoCommandHandler(XiuxianDbContext db) : ICommandHandler
{
    public string Name => "打坐";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == context.Message.SenderWxId, cancellationToken);
        if (p is null) return CommandResult.Reply(ZhengfaTexts.NeedRegister);
        if (p.CurrentMapId != -100) return CommandResult.Reply($"@{p.NickName ?? p.Id.ToString()}\n❌请先发送【移动洞府】进入洞府");
        if (!string.IsNullOrEmpty(p.AfkType)) return CommandResult.Reply($"@{p.NickName ?? p.Id.ToString()}\n❌请先结束{p.AfkType}状态");
        p.AfkType = "打坐";
        p.AfkMapId = -100;
        p.AfkStartedAt = DateTimeOffset.UtcNow;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var delay = InventoryHelper.Get(inv, "delay_token");
        var cn = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(8));
        return CommandResult.Reply($"""
            @{p.NickName ?? p.Id.ToString()}
            🧘‍♂已成功开始打坐
            🕐开始时间：{cn:HH:mm}
            🆙当前延时令牌：{delay}个，最长打坐12小时

            🔍发送【状态】查看当前状态
            ⏸发送【结束打坐】停止打坐
            """);
    }
}

public sealed class EndDazuoCommandHandler(XiuxianDbContext db) : ICommandHandler
{
    public string Name => "结束打坐";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == context.Message.SenderWxId, cancellationToken);
        if (p is null) return CommandResult.Reply(ZhengfaTexts.NeedRegister);
        if (p.AfkType != "打坐" || p.AfkStartedAt is null)
            return CommandResult.Reply($"@{p.NickName ?? p.Id.ToString()}\n❌当前未在打坐");
        var elapsed = DateTimeOffset.UtcNow - p.AfkStartedAt.Value;
        if (elapsed > TimeSpan.FromHours(12)) elapsed = TimeSpan.FromHours(12);
        var hours = elapsed.TotalHours;
        var baseCult = (long)(p.Level * 160 * hours);
        var bonusCult = (long)(baseCult * 0.35);
        var cult = baseCult + bonusCult;
        var baseInsight = (long)(p.Level * 160 * hours);
        var insight = (long)(baseInsight * (1 + p.CaveLevel * 0.02 + p.SpiritArrayLevel * 0.01));
        var stones = (long)(p.Level * 20 * hours);
        var energy = Math.Min(100, (int)Math.Floor(hours * 15));
        p.Cultivation += cult;
        p.Insight += insight;
        p.SpiritStones += stones;
        p.Energy = Math.Min(200, p.Energy + energy);
        p.AfkType = null;
        p.AfkMapId = null;
        p.AfkStartedAt = null;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return CommandResult.Reply($"""
            @{p.NickName ?? p.Id.ToString()}
            ⏹结束打坐，打坐{FormatDuration(elapsed)}
            🧘🏻‍♂基础修为：{baseCult}+{bonusCult}
            📖心法加成：0%+0%
            ⛰灵脉加成：0%
            🎟月卡加成：0%
            ❤‍🔥称号加成：0%+0%
            🥳唯一主角加成：0%
            🐲守护生肖加成：0%
            💸区服等级修为×100%
            🕐双倍修为：0
            🎉共获得修为：{cult}

            🧘🏻‍♂基础感悟：{baseInsight}+0
            🔯灵阵加成：{p.SpiritArrayLevel}%
            ⛰灵脉加成：0%
            🎟月卡加成：0%
            ❤‍🔥称号加成：0%+0%
            🥳唯一主角加成：0%
            ♋️守护星座加成：0%
            🕐双倍感悟：0
            🎉共获得感悟：{insight}

            🟨获得灵石：{stones}
            👜其他奖励：心法残卷×1、副本令牌×1
            🎓技能奖励：当前技能熟练度+{Math.Max(1, p.CaveLevel * 10)}
            🍫回复精力：{energy}
            🐉御兽修为：{Math.Max(1, (int)(hours * 100))}
            """);
    }

    private static string FormatDuration(TimeSpan t) => t.TotalHours >= 1 ? $"{(int)t.TotalHours}时{t.Minutes}分" : t.TotalMinutes >= 1 ? $"{t.Minutes}分{t.Seconds}秒" : $"{Math.Max(0, t.Seconds)}秒";
}

public sealed class StatusCommandHandler(XiuxianDbContext db) : ICommandHandler
{
    public string Name => "状态";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == context.Message.SenderWxId, cancellationToken);
        if (p is null) return CommandResult.Reply(ZhengfaTexts.NeedRegister);
        if (string.IsNullOrEmpty(p.AfkType) || p.AfkStartedAt is null)
            return CommandResult.Reply($"@{p.NickName ?? p.Id.ToString()}\n😀你当前状态良好\n🗺你当前正在地图：{(p.CurrentMapId == -100 ? "洞府" : "-")}");
        var elapsed = DateTimeOffset.UtcNow - p.AfkStartedAt.Value;
        var map = p.AfkMapId == -100 ? "洞府" : "-";
        var icon = p.AfkType == "打坐" ? "🧘‍♂" : "🚀";
        var cn = p.AfkStartedAt.Value.ToOffset(TimeSpan.FromHours(8));
        return CommandResult.Reply($"""
            @{p.NickName ?? p.Id.ToString()}
            😀你当前状态良好
            🗺你当前正在地图：{map}
            {icon}当前正在：{p.AfkType}
            🕐开始时间：{cn:MM-dd  HH:mm}
            🕐截至现在共：{FormatDuration(elapsed)}
            """);
    }

    private static string FormatDuration(TimeSpan t) => t.TotalHours >= 1 ? $"{(int)t.TotalHours}时{t.Minutes}分" : t.TotalMinutes >= 1 ? $"{t.Minutes}分{t.Seconds}秒" : $"{Math.Max(0, t.Seconds)}秒";
}
