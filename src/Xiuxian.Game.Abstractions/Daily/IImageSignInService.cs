namespace Xiuxian.Game.Abstractions.Daily;

public interface IImageSignInService
{
    Task<(bool Ok, string Reply)> SignInAsync(string wxId, CancellationToken ct = default);
    Task<string> ShowStreakAsync(string wxId, CancellationToken ct = default);
}
