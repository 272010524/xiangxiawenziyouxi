namespace Xiuxian.Infrastructure.Data.Entities;

public sealed class PlayerTradeEntity
{
    public long Id { get; set; }
    public required string FromWxId { get; set; }
    public required string ToWxId { get; set; }
    /// <summary>pending | completed | cancelled | expired</summary>
    public required string Status { get; set; }
    public string OfferJson { get; set; } = "{}";
    public string RequestJson { get; set; } = "{}";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}
