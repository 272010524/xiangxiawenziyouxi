namespace Xiuxian.Game.Abstractions.Kunlun;

public interface IKunlunCultivationRoomService
{
    Task<string> ShowMenuAsync(string wxId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> EnterRoomAsync(string wxId, int roomSlot, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> StartCultivateAsync(string wxId, int hours, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> EndCultivateAsync(string wxId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> InviteDualAsync(string wxId, string? targetWxId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> AcceptDualAsync(string wxId, string? inviterWxId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> EndDualAsync(string wxId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> ClaimDualAsync(string wxId, CancellationToken ct = default);
}
