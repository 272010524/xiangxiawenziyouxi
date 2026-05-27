using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Admin;
using Xiuxian.Game.Abstractions.Endgame;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Admin;

public sealed class PlayerAdminService(
    XiuxianDbContext db,
    GameConfigStore config,
    IEndgameService endgame) : IPlayerAdminService
{
    public async Task<IReadOnlyList<PlayerMemberDto>> ListMembersAsync(CancellationToken cancellationToken = default)
    {
        var list = await db.Players.AsNoTracking()
            .ToListAsync(cancellationToken);
        return list
            .OrderByDescending(p => p.UpdatedAt)
            .Select(ToDtoSafe)
            .ToList();
    }

    public Task<int> CountPlayersAsync(CancellationToken cancellationToken = default) =>
        db.Players.AsNoTracking().CountAsync(cancellationToken);

    public async Task<PagedMembersResult> ListMembersPagedAsync(
        PagedMembersQuery query,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 200);
        var search = query.Search?.Trim();

        var q = db.Players.AsNoTracking();
        if (!string.IsNullOrEmpty(search))
        {
            q = q.Where(p =>
                EF.Functions.Like(p.WxId, $"%{search}%") ||
                (p.NickName != null && EF.Functions.Like(p.NickName, $"%{search}%")));
        }

        var total = await q.CountAsync(cancellationToken);
        var sortBy = query.SortBy?.Trim().ToLowerInvariant() ?? "updatedat";
        var desc = query.SortDesc;
        var needsClientSort = sortBy is "updatedat" or "combatpower" or "afk";
        List<PlayerMemberDto> result;
        if (needsClientSort)
        {
            var all = (await q.ToListAsync(cancellationToken)).Select(ToDtoSafe);
            var ordered = sortBy switch
            {
                "combatpower" => desc ? all.OrderByDescending(i => i.CombatPower) : all.OrderBy(i => i.CombatPower),
                "afk" => desc ? all.OrderByDescending(i => i.AfkType) : all.OrderBy(i => i.AfkType),
                _ => desc ? all.OrderByDescending(i => i.UpdatedAt) : all.OrderBy(i => i.UpdatedAt),
            };
            result = ordered.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        }
        else
        {
            q = sortBy switch
            {
                "wxid" => desc ? q.OrderByDescending(p => p.WxId) : q.OrderBy(p => p.WxId),
                "nickname" => desc ? q.OrderByDescending(p => p.NickName) : q.OrderBy(p => p.NickName),
                "level" => desc ? q.OrderByDescending(p => p.Level) : q.OrderBy(p => p.Level),
                "realmname" => desc ? q.OrderByDescending(p => p.RealmName) : q.OrderBy(p => p.RealmName),
                "cultivation" => desc ? q.OrderByDescending(p => p.Cultivation) : q.OrderBy(p => p.Cultivation),
                "spiritstones" => desc ? q.OrderByDescending(p => p.SpiritStones) : q.OrderBy(p => p.SpiritStones),
                _ => q.OrderByDescending(p => p.Id),
            };
            var items = await q
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);
            result = items.Select(ToDtoSafe).ToList();
        }

        return new PagedMembersResult(result, total, page, pageSize);
    }

    public async Task<PlayerMemberDto?> GetMemberAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        return p is null ? null : ToDtoSafe(p);
    }

    public async Task<(bool Ok, string Message)> SetGmAsync(string wxId, bool isGm, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, "玩家不存在");
        PlayerFlagsHelper.SetGm(p, isGm);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, isGm ? $"✅已设为 GM：{DisplayName(p)}" : $"✅已取消 GM：{DisplayName(p)}");
    }

    public async Task<(bool Ok, string Message)> GrantItemAsync(
        string wxId,
        string itemKey,
        int count,
        CancellationToken cancellationToken = default)
    {
        if (count <= 0) return (false, "数量必须大于 0");
        var def = config.Items.Items.FirstOrDefault(i => i.Key.Equals(itemKey, StringComparison.OrdinalIgnoreCase));
        if (def is null) return (false, $"未知物品 key：{itemKey}");

        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, "玩家不存在");

        var inv = InventoryHelper.Parse(p.InventoryJson);
        InventoryHelper.Add(inv, def.Key, count);
        InventoryHelper.Save(p, inv);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"✅已向 {DisplayName(p)} 发放 {def.Name}×{count}");
    }

    public async Task<(bool Ok, string Message)> GrantAllItemsAsync(
        string wxId,
        int countEach,
        CancellationToken cancellationToken = default)
    {
        if (countEach <= 0) return (false, "数量必须大于 0");
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, "玩家不存在");

        var inv = InventoryHelper.Parse(p.InventoryJson);
        foreach (var item in config.Items.Items)
            InventoryHelper.Add(inv, item.Key, countEach);
        InventoryHelper.Save(p, inv);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"✅已向 {DisplayName(p)} 发放全部 {config.Items.Items.Count} 种物品，各×{countEach}");
    }

    public async Task<(bool Ok, string Message)> SetLevelAsync(
        string wxId,
        int level,
        CancellationToken cancellationToken = default)
    {
        if (level < 1) return (false, "等级必须 >= 1");
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, "玩家不存在");

        var max = await endgame.GetMaxLevelAsync(wxId, cancellationToken);
        if (level > max) level = max;

        p.Level = level;
        p.RealmName = config.GetRealmName(level);
        p.Cultivation = 0;
        p.PotConstitution = 0;
        p.PotStrength = 0;
        p.PotEndurance = 0;
        p.PotAgility = 0;
        p.UnallocatedPotential = PlayerService.TotalPotentialForLevel(level);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        var snap = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config);
        return (true, $"✅已将 {DisplayName(p)} 重置为 Lv.{level} {p.RealmName}\n🩸生命:{snap.MaxHp} 🗡攻击:{snap.Attack} 🛡防御:{snap.Defense}\n🪫潜能:{p.UnallocatedPotential}");
    }

    public async Task<(bool Ok, string Message)> AddSpiritStonesAsync(
        string wxId,
        long amount,
        CancellationToken cancellationToken = default)
    {
        if (amount <= 0) return (false, "数量必须大于 0");
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, "玩家不存在");
        p.SpiritStones += amount;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"✅已向 {DisplayName(p)} 增加灵石 {amount:N0}，当前 {p.SpiritStones:N0}");
    }

    public async Task<(bool Ok, string Message)> AddCultivationAsync(
        string wxId,
        long amount,
        CancellationToken cancellationToken = default)
    {
        if (amount <= 0) return (false, "数量必须大于 0");
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, "玩家不存在");
        p.Cultivation += amount;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"✅已向 {DisplayName(p)} 增加修为 {amount:N0}，当前 {p.Cultivation:N0}");
    }

    public async Task<(bool Ok, string Message)> ClearAllGameDataAsync(CancellationToken cancellationToken = default)
    {
        var playerCount = await db.Players.CountAsync(cancellationToken);
        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await db.SpiritVeinSlots.ExecuteDeleteAsync(cancellationToken);
            await db.MessageDedups.ExecuteDeleteAsync(cancellationToken);
            await db.Parties.ExecuteDeleteAsync(cancellationToken);
            await db.Guilds.ExecuteDeleteAsync(cancellationToken);
            await db.Players.ExecuteDeleteAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return (true, $"✅已清空全部游戏数据，原有 {playerCount} 名玩家。群绑定设置未改动。");
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync(CancellationToken.None);
            return (false, $"清空失败：{ex.Message}");
        }
    }

    public async Task<(bool Ok, string Message)> UpdateProfileAsync(
        PlayerProfileEditDto edit,
        CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayerAsync(edit.WxId, cancellationToken);
        if (p is null) return (false, "玩家不存在");

        if (edit.NickName is not null) p.NickName = edit.NickName.Trim();
        if (edit.Level is { } lv)
        {
            if (lv < 1) return (false, "等级必须 >= 1");
            var max = await endgame.GetMaxLevelAsync(edit.WxId, cancellationToken);
            p.Level = Math.Min(lv, max);
            p.RealmName = config.GetRealmName(p.Level);
        }
        if (edit.RealmName is not null) p.RealmName = edit.RealmName;
        if (edit.Cultivation is { } c) p.Cultivation = c;
        if (edit.SpiritStones is { } s) p.SpiritStones = s;
        if (edit.SpiritCrystals is { } sc) p.SpiritCrystals = sc;
        if (edit.BoundTianJing is { } bt) p.BoundTianJing = bt;
        if (edit.TianJing is { } tj) p.TianJing = tj;
        if (edit.RedName is { } rn) p.RedName = rn;
        if (edit.MaxMapUnlocked is { } mm) p.MaxMapUnlocked = mm;
        if (edit.CurrentMapId is { } cm) p.CurrentMapId = cm;
        if (edit.Energy is { } en) p.Energy = en;
        if (edit.Insight is { } ins) p.Insight = ins;
        if (edit.TowerFloor is { } tf) p.TowerFloor = tf;
        if (edit.IsGm is { } gm) PlayerFlagsHelper.SetGm(p, gm);

        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"✅已更新 {DisplayName(p)} 档案");
    }

    public IReadOnlyList<(string Key, string Name)> GetAllItemDefinitions() =>
        config.Items.Items.Select(i => (i.Key, i.Name)).ToList();

    private async Task<PlayerEntity?> RequirePlayerAsync(string wxId, CancellationToken cancellationToken) =>
        await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);

    private PlayerMemberDto ToDtoSafe(PlayerEntity p)
    {
        try
        {
            var expToNext = config.GetExpToNext(p.Level);
            var combatPower = AttributeCalculator.ToSnapshot(p, expToNext, config).CombatPower;
            return ToDto(p, expToNext, combatPower);
        }
        catch
        {
            return ToDto(p, Math.Max(1, p.Level) * 1000L, p.Level * 100L);
        }
    }

    private static PlayerMemberDto ToDto(PlayerEntity p, long expToNext, long combatPower) =>
        new()
        {
            Id = p.Id,
            WxId = p.WxId,
            NickName = p.NickName,
            Level = p.Level,
            RealmName = p.RealmName,
            Cultivation = p.Cultivation,
            ExpToNext = expToNext,
            SpiritStones = p.SpiritStones,
            SpiritCrystals = p.SpiritCrystals,
            BoundTianJing = p.BoundTianJing,
            TianJing = p.TianJing,
            RedName = p.RedName,
            MaxMapUnlocked = p.MaxMapUnlocked,
            CurrentMapId = p.CurrentMapId,
            CombatPower = combatPower,
            IsGm = PlayerFlagsHelper.IsGm(p),
            AfkType = p.AfkType,
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt
        };

    private static string DisplayName(PlayerEntity p) =>
        string.IsNullOrWhiteSpace(p.NickName) ? p.WxId : $"{p.NickName}({p.WxId})";
}
