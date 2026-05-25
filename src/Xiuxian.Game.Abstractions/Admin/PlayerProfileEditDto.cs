namespace Xiuxian.Game.Abstractions.Admin;

public sealed class PlayerProfileEditDto
{
    public required string WxId { get; init; }
    public string? NickName { get; init; }
    public int? Level { get; init; }
    public string? RealmName { get; init; }
    public long? Cultivation { get; init; }
    public long? SpiritStones { get; init; }
    public long? SpiritCrystals { get; init; }
    public long? BoundTianJing { get; init; }
    public long? TianJing { get; init; }
    public int? RedName { get; init; }
    public int? MaxMapUnlocked { get; init; }
    public int? CurrentMapId { get; init; }
    public int? Energy { get; init; }
    public long? Insight { get; init; }
    public int? TowerFloor { get; init; }
    public bool? IsGm { get; init; }
}
