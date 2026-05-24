using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Mentorship;
using Xiuxian.Game.Content;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Mentorship;

public sealed class MentorshipService(XiuxianDbContext db, GameConfigStore config) : IMentorshipService
{
    public async Task<string> ShowMentorshipAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return "请先【注册】";
        var st = MentorshipStateHelper.Load(p);
        var masterName = st.MasterWxId is null ? "无" : await NameOf(st.MasterWxId, ct);
        var disciples = new List<string>();
        foreach (var d in st.DiscipleWxIds)
            disciples.Add(await NameOf(d, ct));
        return $"""
            =====🧙师徒🧙=====
            师父：{masterName}
            徒弟：{(disciples.Count == 0 ? "无" : string.Join("、", disciples))}（{disciples.Count}/{config.Mentorship.MaxDisciples}）
            待收徒：{st.PendingApprenticeWxIds.Count}  贡献：{st.Contribution}
            =================
            【拜师#师父UID】【同意收徒#徒弟UID】【出师】
            """;
    }

    public async Task<(bool Ok, string Reply)> RequestApprenticeAsync(string wxId, long masterPlayerId, CancellationToken ct = default)
    {
        var apprentice = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (apprentice is null) return (false, "请先【注册】");
        var master = await db.Players.FirstOrDefaultAsync(x => x.Id == masterPlayerId, ct);
        if (master is null) return (false, "师父不存在");
        if (master.WxId == wxId) return (false, "不能拜自己为师");
        var aSt = MentorshipStateHelper.Load(apprentice);
        if (!string.IsNullOrEmpty(aSt.MasterWxId)) return (false, "你已有师父");
        var mSt = MentorshipStateHelper.Load(master);
        if (mSt.DiscipleWxIds.Count >= config.Mentorship.MaxDisciples) return (false, "对方徒弟已满");
        if (mSt.PendingApprenticeWxIds.Contains(wxId)) return (false, "已发送拜师请求");
        mSt.PendingApprenticeWxIds.Add(wxId);
        MentorshipStateHelper.Save(master, mSt);
        master.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"📜已向【{master.NickName ?? master.Id.ToString()}】发送拜师请求");
    }

    public async Task<(bool Ok, string Reply)> AcceptApprenticeAsync(string wxId, long apprenticePlayerId, CancellationToken ct = default)
    {
        var master = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (master is null) return (false, "请先【注册】");
        var apprentice = await db.Players.FirstOrDefaultAsync(x => x.Id == apprenticePlayerId, ct);
        if (apprentice is null) return (false, "徒弟不存在");
        var mSt = MentorshipStateHelper.Load(master);
        if (!mSt.PendingApprenticeWxIds.Contains(apprentice.WxId))
            return (false, "无该玩家的拜师请求");
        if (mSt.DiscipleWxIds.Count >= config.Mentorship.MaxDisciples) return (false, "徒弟已满");
        var aSt = MentorshipStateHelper.Load(apprentice);
        if (!string.IsNullOrEmpty(aSt.MasterWxId)) return (false, "对方已有师父");
        mSt.PendingApprenticeWxIds.Remove(apprentice.WxId);
        mSt.DiscipleWxIds.Add(apprentice.WxId);
        aSt.MasterWxId = wxId;
        MentorshipStateHelper.Save(master, mSt);
        MentorshipStateHelper.Save(apprentice, aSt);
        master.UpdatedAt = apprentice.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"✅收【{apprentice.NickName ?? apprentice.Id.ToString()}】为徒");
    }

    public async Task<(bool Ok, string Reply)> GraduateAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, "请先【注册】");
        var st = MentorshipStateHelper.Load(p);
        if (string.IsNullOrEmpty(st.MasterWxId)) return (false, "你尚未拜师");
        if (st.Contribution < config.Mentorship.GraduateContribution)
            return (false, $"贡献需≥{config.Mentorship.GraduateContribution}");
        var master = await db.Players.FirstOrDefaultAsync(x => x.WxId == st.MasterWxId, ct);
        if (master is not null)
        {
            var mSt = MentorshipStateHelper.Load(master);
            mSt.DiscipleWxIds.Remove(wxId);
            MentorshipStateHelper.Save(master, mSt);
            master.UpdatedAt = DateTimeOffset.UtcNow;
        }
        p.Cultivation += config.Mentorship.GraduateRewards.GetValueOrDefault("cultivation");
        p.SpiritStones += config.Mentorship.GraduateRewards.GetValueOrDefault("spiritStones");
        st.MasterWxId = null;
        st.Contribution = 0;
        MentorshipStateHelper.Save(p, st);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, "🎓出师成功！获得师父传承奖励");
    }

    private async Task<string> NameOf(string wx, CancellationToken ct)
    {
        var pl = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wx, ct);
        return pl is null ? wx : $"{pl.NickName ?? pl.Id.ToString()}(UID{pl.Id})";
    }
}
