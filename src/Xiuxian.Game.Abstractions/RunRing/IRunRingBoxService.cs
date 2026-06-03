namespace Xiuxian.Game.Abstractions.RunRing;

public interface IRunRingBoxService
{
    Task<string> ShowBoxHomeAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> OpenQiankunBoxAsync(string wxId, int count, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> OpenHongmengBoxAsync(string wxId, int count, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> UseHongmengXianqiAsync(string wxId, CancellationToken cancellationToken = default);
}
