namespace Xiuxian.Game.Abstractions.Daily;

public interface IDailyService
{
    Task<string> ShowDailyAsync(string wxId, CancellationToken cancellationToken = default);
    Task<string> ShowReminderAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ClaimMilestonesAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> SignInAsync(string wxId, CancellationToken cancellationToken = default);
    Task RecordTaskAsync(string wxId, string taskKey, int count = 1, CancellationToken cancellationToken = default);
    Task<string?> BuildReminderBroadcastAsync(CancellationToken cancellationToken = default);
}
