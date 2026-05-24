namespace Xiuxian.Infrastructure.Data.Entities;

public sealed class GuildEntity
{
    public long Id { get; set; }
    public required string Name { get; set; }
    public int Level { get; set; } = 1;
    public long Merit { get; set; }
    public required string LeaderWxId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public int MaxMembers(int baseMembers, int perLevel) =>
        baseMembers + (Level - 1) * perLevel;
}
