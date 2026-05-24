using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Team;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Team;

public sealed class TeamService(XiuxianDbContext db, GameConfigStore config) : ITeamService
{
    private const int MaxMembers = 3;

    public async Task<(bool Ok, string Reply)> CreatePartyAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (p.PartyId is not null) return (false, "已在队伍中");
        var party = new PartyEntity
        {
            LeaderWxId = wxId,
            CreatedAt = DateTimeOffset.UtcNow
        };
        TeamHelper.SaveMembers(party, [wxId]);
        db.Parties.Add(party);
        await db.SaveChangesAsync(cancellationToken);
        p.PartyId = party.Id;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🚙队伍创建成功（ID{party.Id}），可【邀请组队#UID】最多{MaxMembers}人");
    }

    public async Task<(bool Ok, string Reply)> InviteMemberAsync(string wxId, long targetPlayerId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (p.PartyId is null) return (false, "请先【创建队伍】");
        var party = await db.Parties.FirstOrDefaultAsync(x => x.Id == p.PartyId, cancellationToken);
        if (party is null) return (false, "队伍不存在");
        if (party.LeaderWxId != wxId) return (false, "仅队长可邀请");
        var members = TeamHelper.ParseMembers(party);
        if (members.Count >= MaxMembers) return (false, "队伍已满");
        var target = await db.Players.FirstOrDefaultAsync(x => x.Id == targetPlayerId, cancellationToken);
        if (target is null) return (false, "玩家不存在");
        if (target.PartyId is not null) return (false, "对方已在队伍中");
        members.Add(target.WxId);
        TeamHelper.SaveMembers(party, members);
        target.PartyId = party.Id;
        target.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"✅【{target.NickName ?? target.Id.ToString()}】加入队伍（{members.Count}/{MaxMembers}）");
    }

    public async Task<string> ShowPartyAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        if (p.PartyId is null) return "未加入队伍。【创建队伍】";
        var party = await db.Parties.AsNoTracking().FirstOrDefaultAsync(x => x.Id == p.PartyId, cancellationToken);
        if (party is null) return "队伍数据异常";
        var members = TeamHelper.ParseMembers(party);
        var lines = new List<string>();
        foreach (var m in members)
        {
            var pl = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == m, cancellationToken);
            var power = pl is null ? 0 : AttributeCalculator.ToSnapshot(pl, config.GetExpToNext(pl.Level), config).CombatPower;
            var role = m == party.LeaderWxId ? "队长" : "队员";
            lines.Add($"{role} {pl?.NickName ?? m} UID{pl?.Id} 战力{power}");
        }
        var teamPower = await TeamHelper.GetTeamCombatPowerAsync(db, config, party, cancellationToken);
        var purpose = party.Purpose switch
        {
            "expedition" => "征伐",
            "hard_dungeon" => "困难副本",
            _ => "常规"
        };
        return $"""
            =====🧙我的队伍🧙=====
            队伍ID：{party.Id} 人数{members.Count}/{MaxMembers} 用途：{purpose}
            组队战力：{teamPower}
            {string.Join("\n", lines)}
            =================
            【邀请组队#UID】【退出队伍】【征伐队伍】
            队长可【东征】或【进入困难副本#编号】
            """;
    }

    public async Task<(bool Ok, string Reply)> LeavePartyAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (p.PartyId is null) return (false, "未在队伍中");
        var party = await db.Parties.FirstOrDefaultAsync(x => x.Id == p.PartyId, cancellationToken);
        if (party is null) { p.PartyId = null; await db.SaveChangesAsync(cancellationToken); return (true, "已离开队伍"); }
        var members = TeamHelper.ParseMembers(party);
        members.Remove(wxId);
        p.PartyId = null;
        if (members.Count == 0 || party.LeaderWxId == wxId)
        {
            foreach (var m in members)
            {
                var pl = await db.Players.FirstOrDefaultAsync(x => x.WxId == m, cancellationToken);
                if (pl is not null) pl.PartyId = null;
            }
            db.Parties.Remove(party);
        }
        else
            TeamHelper.SaveMembers(party, members);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, "已退出队伍");
    }
}
