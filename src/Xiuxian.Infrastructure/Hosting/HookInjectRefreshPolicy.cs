using Xiuxian.Infrastructure.Configuration;

namespace Xiuxian.Infrastructure.Hosting;

/// <summary>
/// 区分「完全手动 inject」与「微信已运行时自动刷新 inject 以恢复 TCP」。
/// 本程序从不直接启动 WeChat.exe，仅可启动 inject.exe 附着到已运行微信。
/// </summary>
public static class HookInjectRefreshPolicy
{
    public static bool ShouldRefreshInject(HookOptions opts) =>
        opts.AutoRefreshInject || opts.AutoStartInject;

    public static string ModeDescription(HookOptions opts) =>
        opts.AutoStartInject
            ? "自动 inject（exe 启动与恢复时刷新）"
            : opts.AutoRefreshInject
                ? "微信已登录时自动刷新 inject（不启动微信）"
                : "完全手动 inject";
}
