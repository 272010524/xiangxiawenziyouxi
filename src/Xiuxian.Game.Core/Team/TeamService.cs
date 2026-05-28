using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Team;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Babies;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Team;

public sealed class TeamService(XiuxianDbContext db, GameConfigStore config) : ITeamService
{
    public async Task<(bool Ok, string Reply)> CreatePartyAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】。");
        if (p.PartyId is not null) return (false, "已在队伍中。");

        var party = new PartyEntity
        {
            LeaderWxId = wxId,
            Purpose = "general",
            CreatedAt = DateTimeOffset.UtcNow
        };
        TeamHelper.SaveMembers(party, [wxId]);
        db.Parties.Add(party);
        await db.SaveChangesAsync(cancellationToken);

        p.PartyId = party.Id;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🆗队伍创建成功（ID{party.Id}），可【@xxx 邀请组队】");
    }

    public async Task<(bool Ok, string Reply)> InviteMemberAsync(
        string wxId,
        long targetPlayerId,
        CancellationToken cancellationToken = default)
    {
        var target = await db.Players.FirstOrDefaultAsync(x => x.Id == PlayerUid.ToInternal(targetPlayerId), cancellationToken)
            ?? await db.Players.FirstOrDefaultAsync(x => x.Id == targetPlayerId, cancellationToken);
        return await InviteMemberCoreAsync(wxId, target, cancellationToken);
    }

    public async Task<(bool Ok, string Reply)> InviteMemberByWxIdAsync(
        string wxId,
        string targetWxId,
        CancellationToken cancellationToken = default)
    {
        var target = await db.Players.FirstOrDefaultAsync(x => x.WxId == targetWxId, cancellationToken);
        return await InviteMemberCoreAsync(wxId, target, cancellationToken);
    }

    public async Task<(bool Ok, string Reply)> AcceptInviteAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】。");
        if (p.PartyId is not null) return (false, "你已经拥有队伍。");

        var flags = PlayerFlagsHelper.Load(p);
        if (flags.PendingPartyInviteId is not { } partyId)
            return (false, "没有待处理的组队邀请。");

        var party = await db.Parties.FirstOrDefaultAsync(x => x.Id == partyId, cancellationToken);
        if (party is null)
        {
            ClearInvite(p, flags);
            await db.SaveChangesAsync(cancellationToken);
            return (false, "组队邀请已失效。");
        }

        var members = TeamHelper.ParseMembers(party);
        if (members.Count >= MaxMembers(party)) return (false, "队伍已满。");
        var check = await ValidateJoinRequirementAsync(p, party, cancellationToken);
        if (!check.Ok) return (false, check.Reply);

        members.Add(wxId);
        TeamHelper.SaveMembers(party, members);
        p.PartyId = party.Id;
        ClearInvite(p, flags);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        var tokenLine = "";
        if (TryGetDungeonId(party, out var dungeonId))
        {
            var d = config.Dungeons.Dungeons.First(x => x.Id == dungeonId);
            var inv = InventoryHelper.Parse(p.InventoryJson);
            tokenLine = $"\n📜当前副本令牌：{InventoryHelper.Get(inv, config.Dungeons.TokenItem)}个\n🆓进入副本需要准备{TokenCost(d)}个副本令牌\n✈即将进入副本";
        }

        return (true, $"🚙已成功组队，等待队长发车{tokenLine}\n【我的队伍】查看队伍");
    }

    public async Task<string> ShowPartyAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】。";
        if (p.PartyId is null) return "未加入队伍。【创建队伍】";
        var party = await db.Parties.AsNoTracking().FirstOrDefaultAsync(x => x.Id == p.PartyId, cancellationToken);
        if (party is null) return "队伍数据异常。";

        var members = TeamHelper.ParseMembers(party);
        var lines = new List<string>();
        foreach (var m in members)
        {
            if (m.StartsWith("baby:", StringComparison.OrdinalIgnoreCase))
            {
                var ownerWxId = m["baby:".Length..];
                var owner = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == ownerWxId, cancellationToken);
                var baby = owner is null ? null : PlayerFlagsHelper.Load(owner).ImmortalBaby;
                if (baby?.Active == true)
                {
                    var babyPower = ImmortalBabyMath.Stats(baby, owner).Power;
                    lines.Add($"🧸仙宝.{baby.Name}\n🧚‍♂境界：仙宝 Lv.{baby.Level}\n💪战力：{babyPower}");
                }
                continue;
            }

            var pl = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == m, cancellationToken);
            var power = pl is null ? 0 : AttributeCalculator.ToSnapshot(pl, config.GetExpToNext(pl.Level), config).CombatPower;
            var role = m == party.LeaderWxId ? "队长" : "队员";
            lines.Add($"{(m == party.LeaderWxId ? "👨🏻‍🦰" : "👩🏻")}{role}.{pl?.NickName ?? m}\n🧚‍♂境界：{pl?.RealmName ?? "-"}(Lv.{pl?.Level ?? 0})\n💪战力：{power}");
        }

        var target = DescribeTarget(party);
        return $"""
            ===🧙我的队伍🧙===
            队伍目标:{target}

            {string.Join("\n", lines)}
            ==============
            【进入副本】队长开启副本
            【开始挑战】队长开启战斗
            【@xxx 邀请组队】邀请某玩家进队
            【解散队伍】队长把当前队伍解散
            【退出队伍】队员可离开队伍
            """;
    }

    public async Task<(bool Ok, string Reply)> LeavePartyAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】。");
        if (p.PartyId is null) return (false, "未在队伍中。");
        var party = await db.Parties.FirstOrDefaultAsync(x => x.Id == p.PartyId, cancellationToken);
        if (party is null)
        {
            p.PartyId = null;
            await db.SaveChangesAsync(cancellationToken);
            return (true, "🆗退出队伍成功");
        }

        var members = TeamHelper.ParseMembers(party);
        if (party.LeaderWxId == wxId && party.Purpose.StartsWith("dungeon_done:", StringComparison.OrdinalIgnoreCase))
        {
            foreach (var memberWxId in members.Where(x => !x.StartsWith("baby:", StringComparison.OrdinalIgnoreCase)))
            {
                var member = await db.Players.FirstOrDefaultAsync(x => x.WxId == memberWxId, cancellationToken);
                if (member is not null)
                {
                    member.PartyId = null;
                    member.UpdatedAt = DateTimeOffset.UtcNow;
                }
            }
            db.Parties.Remove(party);
            await db.SaveChangesAsync(cancellationToken);
            return (true, "🆗退出队伍成功");
        }
        if (party.LeaderWxId == wxId)
            return (false, "🔙队长只能通过【解散队伍】进行退队");
        if (party.Purpose.Contains("_active:", StringComparison.OrdinalIgnoreCase))
            return (false, "❌副本进行中，无法退出队伍");

        members.Remove(wxId);
        TeamHelper.SaveMembers(party, members);
        p.PartyId = null;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, "🆗退出队伍成功");
    }

    public async Task<(bool Ok, string Reply)> DisbandPartyAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】。");
        if (p.PartyId is null) return (false, "未在队伍中。");
        var party = await db.Parties.FirstOrDefaultAsync(x => x.Id == p.PartyId, cancellationToken);
        if (party is null)
        {
            p.PartyId = null;
            await db.SaveChangesAsync(cancellationToken);
            return (true, "🆗解散队伍成功");
        }
        if (party.LeaderWxId != wxId) return (false, "只有队长可以解散队伍。");

        foreach (var memberWxId in TeamHelper.ParseMembers(party).Where(x => !x.StartsWith("baby:", StringComparison.OrdinalIgnoreCase)))
        {
            var member = await db.Players.FirstOrDefaultAsync(x => x.WxId == memberWxId, cancellationToken);
            if (member is not null)
            {
                member.PartyId = null;
                member.UpdatedAt = DateTimeOffset.UtcNow;
            }
        }

        db.Parties.Remove(party);
        await db.SaveChangesAsync(cancellationToken);
        return (true, "🆗解散队伍成功");
    }

    private async Task<(bool Ok, string Reply)> InviteMemberCoreAsync(
        string wxId,
        PlayerEntity? target,
        CancellationToken cancellationToken)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】。");
        if (p.PartyId is null) return (false, "请先【创建队伍】。");
        var party = await db.Parties.FirstOrDefaultAsync(x => x.Id == p.PartyId, cancellationToken);
        if (party is null) return (false, "队伍不存在。");
        if (party.LeaderWxId != wxId) return (false, "仅队长可邀请。");
        if (target is null) return (false, "玩家不存在。");
        if (target.WxId == wxId) return (false, "不能邀请自己。");
        if (target.PartyId is not null) return (false, "🔙邀请失败,对方已有队伍");

        var members = TeamHelper.ParseMembers(party);
        if (members.Count >= MaxMembers(party)) return (false, "队伍已满。");
        var check = await ValidateJoinRequirementAsync(target, party, cancellationToken);
        if (!check.Ok) return (false, check.Reply);

        var flags = PlayerFlagsHelper.Load(target);
        flags.PendingPartyInviteId = party.Id;
        flags.PendingPartyInviteAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        PlayerFlagsHelper.Save(target, flags);
        target.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"@{target.NickName ?? target.Id.ToString()} 收到组队邀请，发送【同意组队】即可加入队伍。");
    }

    private async Task<(bool Ok, string Reply)> ValidateJoinRequirementAsync(
        PlayerEntity p,
        PartyEntity party,
        CancellationToken cancellationToken)
    {
        if (!TryGetDungeonId(party, out var dungeonId)) return (true, "");
        var d = config.Dungeons.Dungeons.FirstOrDefault(x => x.Id == dungeonId);
        if (d is null) return (false, "副本数据异常。");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var tokenCost = TokenCost(d);
        if (InventoryHelper.Get(inv, config.Dungeons.TokenItem) < tokenCost)
            return (false, $"📜副本令牌不足,无法加入队伍，进入【{d.Name}】需要{tokenCost}个副本令牌");
        var power = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config).CombatPower;
        if (power < d.BossPower)
            return (false, $"❌加入队伍失败，进入【{d.Name}】需要{d.BossPower}战力");
        await Task.CompletedTask;
        return (true, "");
    }

    private static void ClearInvite(PlayerEntity p, PlayerFlagsState flags)
    {
        flags.PendingPartyInviteId = null;
        flags.PendingPartyInviteAtUnix = 0;
        PlayerFlagsHelper.Save(p, flags);
    }

    private int MaxMembers(PartyEntity party) =>
        party.Purpose.StartsWith("dungeon:", StringComparison.OrdinalIgnoreCase) ||
        party.Purpose.StartsWith("dungeon_entry:", StringComparison.OrdinalIgnoreCase) ||
        party.Purpose.StartsWith("dungeon_active:", StringComparison.OrdinalIgnoreCase) ||
        party.Purpose.StartsWith("dungeon_done:", StringComparison.OrdinalIgnoreCase)
            ? 5
            : 3;

    private static bool TryGetDungeonId(PartyEntity party, out int dungeonId)
    {
        dungeonId = 0;
        var parts = party.Purpose.Split(':', 2);
        return parts.Length == 2 &&
               (parts[0] is "dungeon" or "dungeon_entry" or "dungeon_active" or "dungeon_done") &&
               int.TryParse(parts[1], out dungeonId);
    }

    private string DescribeTarget(PartyEntity party)
    {
        if (TryGetDungeonId(party, out var dungeonId))
        {
            var name = config.Dungeons.Dungeons.FirstOrDefault(x => x.Id == dungeonId)?.Name ?? $"副本{dungeonId}";
            return $"【{name}】";
        }

        return party.Purpose switch
        {
            "hard_dungeon" => "【困难副本】",
            "expedition" => "【征伐】",
            _ => "【常规】"
        };
    }

    private static int TokenCost(DungeonDef d) =>
        d.TokenCost > 0 ? d.TokenCost : d.Id >= 11 ? 4 : d.Id >= 9 ? 2 : 1;
}
