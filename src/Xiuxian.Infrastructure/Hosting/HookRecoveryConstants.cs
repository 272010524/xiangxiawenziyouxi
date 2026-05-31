namespace Xiuxian.Infrastructure.Hosting;

public static class HookRecoveryConstants
{
    /// <summary>Hook API 在线但超过该秒数未收到回调，判定为残留假死并强制 re-inject。</summary>
    public const int StaleCallbackThresholdSeconds = 120;

    /// <summary>Hook API 在线、本机已监听 TCP，但 Hook 从未连入时的快速恢复阈值。</summary>
    public const int OrphanTcpThresholdSeconds = 20;
}
