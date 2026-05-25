using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Daily;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.Zhengfa;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Daily;

public sealed class ImageSignInService(XiuxianDbContext db, IDailyService daily) : IImageSignInService
{
    public async Task<string> ShowStreakAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var flags = PlayerFlagsHelper.Load(p);
        return $"""
            =====图片签到=====
            连续：{flags.ImageSignInStreak} 天
            累计：{flags.ImageSignInTotal} 次
            今日：{(flags.ImageSignInDate == TodayKey() ? "已签" : "未签")}
            【图片签到】每日一次，连签7天额外灵晶×50
            """;
    }

    public async Task<(bool Ok, string Reply)> SignInAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var flags = PlayerFlagsHelper.Load(p);
        var today = TodayKey();
        if (flags.ImageSignInDate == today)
            return (false, "今日图片签到已完成，明日再来。");

        var yesterday = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(8).Date).AddDays(-1).ToString("yyyy-MM-dd");
        flags.ImageSignInStreak = flags.ImageSignInDate == yesterday ? flags.ImageSignInStreak + 1 : 1;
        flags.ImageSignInDate = today;
        flags.ImageSignInTotal++;
        PlayerFlagsHelper.Save(p, flags);

        var stones = 1500 + p.Level * 80L;
        var crystals = 2 + flags.ImageSignInStreak / 3;
        p.SpiritStones += stones;
        p.SpiritCrystals += crystals;
        var bonus = "";
        if (flags.ImageSignInStreak % 7 == 0)
        {
            p.SpiritCrystals += 50;
            bonus = "\n🎁连签7天奖励灵晶+50";
        }

        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        await daily.RecordTaskAsync(wxId, "signin", 1, ct);
        return (true, $"🖼图片签到成功！连续{flags.ImageSignInStreak}天\n灵石+{stones} 灵晶+{crystals}{bonus}");
    }

    private static string TodayKey() =>
        DateOnly.FromDateTime(DateTime.UtcNow.AddHours(8).Date).ToString("yyyy-MM-dd");
}
