using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Xianqi;
using Xiuxian.Game.Content;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Xianqi;

public sealed class XianqiService(XiuxianDbContext db, GameConfigStore config) : IXianqiService
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public async Task<(bool Ok, string Reply)> ClaimDailyXianqiAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, "请先【注册】");
        if (p.Level >= config.Cooldowns.XianqiDisabledAfterLevel)
            return (false, $"Lv.{config.Cooldowns.XianqiDisabledAfterLevel} 后不可用仙气");
        var st = Load(p);
        var today = DateTime.UtcNow.AddHours(8).ToString("yyyy-MM-dd");
        if (st.LastClaimDay == today) return (false, "今日仙气已领取");
        var cult = config.Cooldowns.XianqiDailyCultivationPerLevel * p.Level;
        var insight = config.Cooldowns.XianqiDailyInsightPerLevel * p.Level;
        p.Cultivation += cult;
        p.Insight += insight;
        st.LastClaimDay = today;
        Save(p, st);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"✨仙气灌注：修为+{cult} 感悟+{insight}");
    }

    private sealed class XianqiState { public string LastClaimDay { get; set; } = ""; }

    private static XianqiState Load(Infrastructure.Data.Entities.PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.XianqiJson)) return new();
        try { return JsonSerializer.Deserialize<XianqiState>(p.XianqiJson, JsonOpts) ?? new(); }
        catch { return new(); }
    }

    private static void Save(Infrastructure.Data.Entities.PlayerEntity p, XianqiState s) =>
        p.XianqiJson = JsonSerializer.Serialize(s, JsonOpts);
}
