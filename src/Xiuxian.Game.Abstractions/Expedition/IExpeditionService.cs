namespace Xiuxian.Game.Abstractions.Expedition;

public interface IExpeditionService
{
    Task<string> ShowExpeditionAsync(string wxId, CancellationToken cancellationToken = default);
    Task<string> ShowExpeditionPartyAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> StartCampaignAsync(string wxId, string campaignKey, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> FightBossAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ContinueFightAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ClaimExpeditionAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> UseExpeditionTokenAsync(string wxId, CancellationToken cancellationToken = default);
}
