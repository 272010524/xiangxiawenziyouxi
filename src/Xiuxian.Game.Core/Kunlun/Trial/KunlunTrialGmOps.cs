using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Kunlun.Trial;

public sealed class KunlunTrialGmOps(XiuxianDbContext db, GameConfigStore config)
{
    public async Task<(bool Ok, string Reply)> ConfigureEntriesAsync(
        string gmWxId, string targetWxId, string action, int amount, CancellationToken ct)
    {
        var gm = await db.Players.FirstOrDefaultAsync(x => x.WxId == gmWxId, ct);
        if (gm is null || !PlayerFlagsHelper.IsGm(gm)) return (false, "❌无 GM 权限");
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == targetWxId, ct);
        if (p is null) return (false, "❌玩家不存在");
        var aux = KunlunTrialStateHelper.Load(p);
        KunlunTrialStateHelper.EnsureDailyReset(aux, DateTimeOffset.UtcNow, config.KunlunTrialRules.ResetHour);
        switch (action)
        {
            case "增加":
                aux.GmTrialEntriesBonus += amount;
                break;
            case "减少":
                aux.GmTrialEntriesBonus = Math.Max(0, aux.GmTrialEntriesBonus - amount);
                break;
            case "设置":
                aux.DailyEntriesUsed = 0;
                aux.GmTrialEntriesBonus = amount;
                break;
            case "无限":
                aux.GmTrialUnlimited = true;
                break;
            case "取消无限":
                aux.GmTrialUnlimited = false;
                break;
            default:
                return (false, "❌动作须为：增加/减少/设置/无限/取消无限");
        }
        KunlunTrialStateHelper.Save(p, aux);
        await db.SaveChangesAsync(ct);
        return (true, $"✅已设置 {p.NickName ?? targetWxId} 试炼次数（奖励剩余：{KunlunTrialStateHelper.DailyRemaining(aux, DailyLimit())}）");
    }

    public async Task<(bool Ok, string Reply)> ConfigureMeritAsync(
        string gmWxId, string targetWxId, string action, int amount, CancellationToken ct)
    {
        var gm = await db.Players.FirstOrDefaultAsync(x => x.WxId == gmWxId, ct);
        if (gm is null || !PlayerFlagsHelper.IsGm(gm)) return (false, "❌无 GM 权限");
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == targetWxId, ct);
        if (p is null) return (false, "❌玩家不存在");
        var aux = KunlunTrialStateHelper.Load(p);
        aux.TrialMerit = action switch
        {
            "增加" => aux.TrialMerit + amount,
            "减少" => Math.Max(0, aux.TrialMerit - amount),
            "设置" => Math.Max(0, amount),
            _ => aux.TrialMerit
        };
        if (action is not ("增加" or "减少" or "设置"))
            return (false, "❌动作须为：增加/减少/设置");
        KunlunTrialStateHelper.Save(p, aux);
        await db.SaveChangesAsync(ct);
        return (true, $"✅{p.NickName ?? targetWxId} debug试炼战功={aux.DebugTrialMerit}（不参与结算/展示）");
    }

    public async Task<(bool Ok, string Reply)> SetRankAsync(
        string gmWxId, string targetWxId, string rankLabel, int? stars, CancellationToken ct)
    {
        var gm = await db.Players.FirstOrDefaultAsync(x => x.WxId == gmWxId, ct);
        if (gm is null || !PlayerFlagsHelper.IsGm(gm)) return (false, "❌无 GM 权限");
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == targetWxId, ct);
        if (p is null) return (false, "❌玩家不存在");
        var ranks = config.KunlunTrialRanks.Ranks;
        KunlunTrialRankDef? rank = int.TryParse(rankLabel, out var id)
            ? ranks.FirstOrDefault(r => r.Id == id)
            : ranks.FirstOrDefault(r => r.Name == rankLabel);
        if (rank is null) return (false, "❌段位不存在");
        var aux = KunlunTrialStateHelper.Load(p);
        aux.TrialRankId = rank.Id;
        aux.TrialStars = Math.Max(0, stars ?? 0);
        KunlunTrialStateHelper.Save(p, aux);
        await db.SaveChangesAsync(ct);
        return (true, $"✅已设置试炼段位：{rank.Name} ⭐{aux.TrialStars}");
    }

    private int DailyLimit()
    {
        var r = config.KunlunTrialRanks;
        return r.DailyAttempts > 0 ? r.DailyAttempts : config.KunlunTrialRules.DailyLimit;
    }
}
