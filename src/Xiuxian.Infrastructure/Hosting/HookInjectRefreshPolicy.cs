using Xiuxian.Infrastructure.Configuration;

namespace Xiuxian.Infrastructure.Hosting;

/// <summary>
/// 区分「会话重连（config + wechat_init）」与「启动 inject.exe」。
/// inject.exe 可能唤起微信登录窗；默认仅 AutoStartInject 才会启动 inject。
/// </summary>
public static class HookInjectRefreshPolicy
{
    /// <summary>exe 重开时自动同步 config、TCP 脉冲、wechat_init（不启动 inject.exe）。</summary>
    public static bool ShouldReconnectSession(HookOptions opts) =>
        opts.AutoRefreshInject || opts.AutoStartInject;

    /// <summary>是否允许本程序启动 inject.exe（仅显式 AutoStartInject）。</summary>
    public static bool ShouldLaunchInjectExe(HookOptions opts) =>
        opts.AutoStartInject;

    [Obsolete("Use ShouldReconnectSession")]
    public static bool ShouldRefreshInject(HookOptions opts) => ShouldReconnectSession(opts);

    public static string ModeDescription(HookOptions opts) =>
        opts.AutoStartInject
            ? "自动 inject（含启动 inject.exe）"
            : opts.AutoRefreshInject
                ? "自动重连 TCP（不启动 inject，不弹微信登录）"
                : "完全手动 inject";
}
