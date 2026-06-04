using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.NascentSoul;

namespace Xiuxian.Game.Commands.Handlers;

internal static class NascentTierArgParser
{
    public static int Parse(string? arg)
    {
        if (string.IsNullOrWhiteSpace(arg)) return 0;
        if (int.TryParse(arg, out var n)) return n;
        return arg switch
        {
            "一重" or "一" or "凝丝" => 1,
            "二重" or "二" or "分念" => 2,
            "三重" or "三" or "照微" => 3,
            "四重" or "四" or "雷音" => 4,
            "五重" or "五" or "摄物" => 5,
            "六重" or "六" or "化道" => 6,
            "七重" or "七" or "法相" => 7,
            _ => 0,
        };
    }
}

public sealed class NascentRealmCommandHandler(INascentSoulService nascent) : ICommandHandler
{
    public string Name => "元婴境界";
    public IEnumerable<string> Aliases => ["元婴境界#2"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var page = context.Args.FirstOrDefault() is "2" or "二" or "后" ? 2 : 1;
        return CommandResult.Reply(await nascent.ShowRealmAsync(context.Message.SenderWxId, page, ct));
    }
}

public sealed class NascentRerefineHandler(INascentSoulService nascent) : ICommandHandler
{
    public string Name => "元婴重凝";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var tier = NascentTierArgParser.Parse(context.Args.FirstOrDefault());
        if (tier <= 0) return CommandResult.Reply("用法：【元婴重凝#一重】或【元婴重凝#1】");
        var (ok, reply) = await nascent.RerefineRealmAsync(context.Message.SenderWxId, tier, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class NascentDinglingRerefineHandler(INascentSoulService nascent) : ICommandHandler
{
    public string Name => "定灵重凝";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (context.Args.Count < 2)
            return CommandResult.Reply("用法：【定灵重凝#六重#资质】或【定灵重凝#6#资质#神识】");
        var tier = NascentTierArgParser.Parse(context.Args[0]);
        var locks = context.Args.Skip(1).Select(NormalizeLock).Where(x => x.Length > 0).Take(2).ToList();
        if (tier <= 0) return CommandResult.Reply("❌境界参数无效");
        var (ok, reply) = await nascent.DinglingRerefineAsync(context.Message.SenderWxId, tier, locks, ct);
        return CommandResult.Reply(reply);
    }

    private static string NormalizeLock(string s) => s.Trim() switch
    {
        "资质" or "灵根" => "资质",
        "神识" => "神识",
        "生命" => "生命",
        "攻击" => "攻击",
        "防御" => "防御",
        _ => s.Trim(),
    };
}

public sealed class BatchExploreHandler(INascentSoulService nascent) : ICommandHandler
{
    public string Name => "一键探索";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var mapId) || mapId <= 0)
            return CommandResult.Reply("用法：【一键探索#地图编号】");
        var (ok, reply) = await nascent.BatchExploreAsync(context.Message.SenderWxId, mapId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class RelicListHandler(INascentSoulService nascent) : ICommandHandler
{
    public string Name => "秘境";
    public IEnumerable<string> Aliases => ["遗迹列表"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        int? lv = int.TryParse(context.Args.FirstOrDefault(), out var n) && n > 0 ? n : null;
        return CommandResult.Reply(await nascent.ShowRelicListAsync(context.Message.SenderWxId, lv, ct));
    }
}

public sealed class RelicSignupHandler(INascentSoulService nascent) : ICommandHandler
{
    public string Name => "报名秘境";
    public IEnumerable<string> Aliases => ["报名遗迹#编号"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!long.TryParse(context.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply("用法：【报名秘境#编号】");
        var (ok, reply) = await nascent.SignupRelicAsync(context.Message.SenderWxId, id, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class RelicClaimHandler(INascentSoulService nascent) : ICommandHandler
{
    public string Name => "领取秘境";
    public IEnumerable<string> Aliases => ["领取遗迹"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await nascent.ClaimRelicAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class IdentifyXianYuanBatchHandler(INascentSoulService nascent) : ICommandHandler
{
    public string Name => "一键鉴定仙缘";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await nascent.IdentifyXianYuanAsync(context.Message.SenderWxId, 0, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class IdentifyXianYuanCountHandler(INascentSoulService nascent) : ICommandHandler
{
    public string Name => "鉴定仙缘";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var count = int.TryParse(context.Args.FirstOrDefault(), out var n) && n > 0 ? n : 1;
        var (ok, reply) = await nascent.IdentifyXianYuanAsync(context.Message.SenderWxId, count, ct);
        return CommandResult.Reply(reply);
    }
}

public abstract class ExploreChoiceHandlerBase(INascentSoulService nascent, int index) : ICommandHandler
{
    public string Name => $"机遇{index}";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await nascent.ResolveExploreChoiceAsync(context.Message.SenderWxId, index, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ExploreChoice1Handler(INascentSoulService n) : ExploreChoiceHandlerBase(n, 1);
public sealed class ExploreChoice2Handler(INascentSoulService n) : ExploreChoiceHandlerBase(n, 2);
public sealed class ExploreChoice3Handler(INascentSoulService n) : ExploreChoiceHandlerBase(n, 3);
