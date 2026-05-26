namespace Xiuxian.Game.Abstractions.Admin;

public sealed class PlayerMemberDto
{
    public long Id { get; init; }
    public required string WxId { get; init; }
    public string? NickName { get; init; }
    public int Level { get; init; }
    public string RealmName { get; init; } = "";
    public long Cultivation { get; init; }
    public long ExpToNext { get; init; }
    public long SpiritStones { get; init; }
    public long SpiritCrystals { get; init; }
    public long BoundTianJing { get; init; }
    public long TianJing { get; init; }
    public int RedName { get; init; }
    public int MaxMapUnlocked { get; init; }
    public int CurrentMapId { get; init; }
    public long CombatPower { get; init; }
    public bool IsGm { get; init; }
    public string? AfkType { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}

public interface IPlayerAdminService
{
    Task<IReadOnlyList<PlayerMemberDto>> ListMembersAsync(CancellationToken cancellationToken = default);

    Task<int> CountPlayersAsync(CancellationToken cancellationToken = default);

    Task<PagedMembersResult> ListMembersPagedAsync(
        PagedMembersQuery query,
        CancellationToken cancellationToken = default);

    Task<PlayerMemberDto?> GetMemberAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Message)> SetGmAsync(string wxId, bool isGm, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Message)> GrantItemAsync(string wxId, string itemKey, int count, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Message)> GrantAllItemsAsync(string wxId, int countEach, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Message)> SetLevelAsync(string wxId, int level, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Message)> AddSpiritStonesAsync(string wxId, long amount, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Message)> AddCultivationAsync(string wxId, long amount, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Message)> ClearAllGameDataAsync(CancellationToken cancellationToken = default);
    Task<(bool Ok, string Message)> UpdateProfileAsync(PlayerProfileEditDto edit, CancellationToken cancellationToken = default);
    IReadOnlyList<(string Key, string Name)> GetAllItemDefinitions();
}
