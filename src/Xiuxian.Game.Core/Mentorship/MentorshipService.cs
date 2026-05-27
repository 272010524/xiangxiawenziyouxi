using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Mentorship;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Mentorship;

public sealed class MentorshipService(XiuxianDbContext db) : IMentorshipService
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
        var cap = Math.Min(4, Math.Max(1, p.PartnerBondLevel / 3 + 1));
        var lines = disciples.Select((x, i) => $"[{i + 1}]{x}\n师徒值：{st.Contribution}");
        return $"""
            @{p.NickName ?? p.Id.ToString()}
            =====🧙师徒🧙=====
            👨‍🏫我的师父：{masterName}
            🎓我的徒弟：[{disciples.Count}/{cap}]
            {(disciples.Count == 0 ? "无" : string.Join("\n", lines))}

            👨‍🏫名师等级：1  [{st.Contribution}/4500]
            🏆可用名师值：{st.Contribution}
            🔖叛出师门令:0
            🔖逐出师门令:0
            🔖绝师令 :0
            ==============
            【师徒指令】查看所有指令
            """;
    }

    public async Task<(bool Ok, string Reply)> RequestApprenticeAsync(string wxId, long masterPlayerId, CancellationToken ct = default)
    {
        var apprentice = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (apprentice is null) return (false, "请先【注册】");
        var master = await db.Players.FirstOrDefaultAsync(x => x.Id == masterPlayerId, ct);
        if (master is null) return (false, $"@{apprentice.NickName ?? apprentice.Id.ToString()} ❌师父不存在");
        if (master.Level < apprentice.Level + 20) return (false, $"@{apprentice.NickName ?? apprentice.Id.ToString()} ❌师父需比徒弟高20级及以上");
        var aSt = MentorshipStateHelper.Load(apprentice);
        if (!string.IsNullOrEmpty(aSt.MasterWxId)) return (false, $"@{apprentice.NickName ?? apprentice.Id.ToString()} ❌你已有师父");
        var mSt = MentorshipStateHelper.Load(master);
        if (mSt.DiscipleWxIds.Count >= 4) return (false, $"@{apprentice.NickName ?? apprentice.Id.ToString()} ❌对方徒弟已满");
        mSt.PendingApprenticeWxIds.Add(wxId);
        MentorshipStateHelper.Save(master, mSt);
        await db.SaveChangesAsync(ct);
        return (true, $"@{master.NickName ?? master.Id.ToString()} 收到拜师请求，可发送【同意收徒#{apprentice.Id}】");
    }

    public async Task<(bool Ok, string Reply)> AcceptApprenticeAsync(string wxId, long apprenticePlayerId, CancellationToken ct = default)
    {
        var master = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (master is null) return (false, "请先【注册】");
        var apprentice = await db.Players.FirstOrDefaultAsync(x => x.Id == apprenticePlayerId, ct);
        if (apprentice is null) return (false, $"@{master.NickName ?? master.Id.ToString()} ❌徒弟不存在");
        var mSt = MentorshipStateHelper.Load(master);
        var aSt = MentorshipStateHelper.Load(apprentice);
        if (mSt.DiscipleWxIds.Count >= 4) return (false, $"@{master.NickName ?? master.Id.ToString()} ❌徒弟已满");
        mSt.PendingApprenticeWxIds.Remove(apprentice.WxId);
        mSt.DiscipleWxIds.Add(apprentice.WxId);
        aSt.MasterWxId = wxId;
        MentorshipStateHelper.Save(master, mSt);
        MentorshipStateHelper.Save(apprentice, aSt);
        await db.SaveChangesAsync(ct);
        return (true, $"@{master.NickName ?? master.Id.ToString()} ✅收【{apprentice.NickName ?? apprentice.Id.ToString()}】为徒");
    }

    public async Task<(bool Ok, string Reply)> GraduateAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, "请先【注册】");
        var st = MentorshipStateHelper.Load(p);
        if (string.IsNullOrEmpty(st.MasterWxId)) return (false, $"@{p.NickName ?? p.Id.ToString()} ❌你尚未拜师");
        if (st.Contribution < 100) return (false, $"@{p.NickName ?? p.Id.ToString()} ❌师徒值需满100后可出师");
        p.Cultivation += Math.Max(100, p.Level * p.Level * 2L);
        p.Insight += Math.Max(100, p.Level * p.Level * 2L);
        var master = await db.Players.FirstOrDefaultAsync(x => x.WxId == st.MasterWxId, ct);
        if (master is not null)
        {
            var ms = MentorshipStateHelper.Load(master);
            ms.DiscipleWxIds.Remove(wxId);
            ms.Contribution += 100;
            MentorshipStateHelper.Save(master, ms);
        }
        st.MasterWxId = null;
        st.Contribution = 0;
        MentorshipStateHelper.Save(p, st);
        await db.SaveChangesAsync(ct);
        return (true, $"@{p.NickName ?? p.Id.ToString()} 🎓出师成功，获得师门传承奖励");
    }

    private async Task<string> NameOf(string wx, CancellationToken ct)
    {
        var pl = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wx, ct);
        return pl is null ? wx : pl.NickName ?? pl.Id.ToString();
    }
}
