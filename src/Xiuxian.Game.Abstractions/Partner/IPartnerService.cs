namespace Xiuxian.Game.Abstractions.Partner;

public interface IPartnerService
{
    Task<string> ShowPartnerAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> RequestPartnerAsync(string wxId, long targetPlayerId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> RequestPartnerByWxIdAsync(string wxId, string targetWxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> AcceptPartnerAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> DualCultivateAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> BreakPartnerAsync(string wxId, CancellationToken cancellationToken = default);
}
