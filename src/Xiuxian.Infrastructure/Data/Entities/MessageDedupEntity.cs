namespace Xiuxian.Infrastructure.Data.Entities;

public sealed class MessageDedupEntity
{
    public required string MessageId { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
}
