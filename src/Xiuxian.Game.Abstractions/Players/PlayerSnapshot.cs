namespace Xiuxian.Game.Abstractions.Players;

public sealed class PlayerSnapshot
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
    public int PotConstitution { get; init; }
    public int PotStrength { get; init; }
    public int PotEndurance { get; init; }
    public int PotAgility { get; init; }
    public int UnallocatedPotential { get; init; }
    public string? AfkType { get; init; }
    public int? AfkMapId { get; init; }
    public DateTimeOffset? AfkStartedAt { get; init; }
    public int CurrentMapId { get; init; }
    public int CaveLevel { get; init; }
    public int SpiritArrayLevel { get; init; }
    public long CombatPower { get; init; }
    public long MaxHp { get; init; }
    public long Attack { get; init; }
    public long Defense { get; init; }
    public long Hit { get; init; }
    public long Dodge { get; init; }
    public long Crit { get; init; }
    public long Resilience { get; init; }
}
