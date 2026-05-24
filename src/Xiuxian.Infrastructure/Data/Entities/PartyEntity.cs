namespace Xiuxian.Infrastructure.Data.Entities;

public sealed class PartyEntity
{
    public long Id { get; set; }
    public required string LeaderWxId { get; set; }
    /// <summary>JSON array of member WxIds including leader</summary>
    public string MembersJson { get; set; } = "[]";
    public string Purpose { get; set; } = "general";
    public DateTimeOffset CreatedAt { get; set; }
}
