namespace Xiuxian.Desktop.ViewModels;

public sealed class MemberRowViewModel
{
    public long Id { get; init; }
    public required string WxId { get; init; }
    public string NickName { get; init; } = "";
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
    public string UpdatedAtText { get; init; } = "";

    public string GmBadge => IsGm ? "GM" : "";
    public string DisplayNick => string.IsNullOrWhiteSpace(NickName) ? "—" : NickName;
    public string LevelText => $"Lv.{Level}";
    public string CultivationText => $"{Cultivation:N0}/{ExpToNext:N0}";
    public string AfkText => string.IsNullOrEmpty(AfkType) ? "—" : AfkType!;
}
