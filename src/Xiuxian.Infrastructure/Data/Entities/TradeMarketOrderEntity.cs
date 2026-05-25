namespace Xiuxian.Infrastructure.Data.Entities;

public sealed class TradeMarketOrderEntity
{
    public long Id { get; set; }
    public required string SellerWxId { get; set; }
    /// <summary>sell | buy</summary>
    public required string Side { get; set; }
    public required string AssetType { get; set; }
    public string? AssetKey { get; set; }
    public int Quantity { get; set; }
    public int QuantityRemaining { get; set; }
    public long TotalPriceStones { get; set; }
    public long UnitPriceStones { get; set; }
    public string EscrowJson { get; set; } = "{}";
    public required string Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}
