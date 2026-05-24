namespace Xiuxian.Infrastructure.Data.Entities;

public sealed class SpiritVeinSlotEntity
{
    public long Id { get; set; }
    public required string TierKey { get; set; }
    public int SlotIndex { get; set; }
    public string? HolderWxId { get; set; }
    public long? HolderPlayerId { get; set; }
    public string? HolderNickName { get; set; }
}
