using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xiuxian.Infrastructure.Configuration;
using Xiuxian.Infrastructure.Paths;

namespace Xiuxian.Infrastructure.Hosting;

/// <summary>
/// 启动 x64 inject.exe；JSON 参数使用当前实际监听端口（与界面「复制 Inject」一致）。
/// </summary>
public sealed class HookInjectLauncher(
    IOptions<HookOptions> options,
    HookTcpListenState tcpListenState,
    DataPaths dataPaths,
    ILogger<HookInjectLauncher> logger)
{
    private DateTimeOffset _lastLaunchAt = DateTimeOffset.MinValue;

    public bool TryLaunch(out string? error, bool bypassCooldown = false)
    {
        error = null;
        var opts = options.Value;
        var injectExe = ResolveExecutable(opts.InjectExePath);
        if (injectExe is null)
        {
            error = "未找到 inject 程序，请在配置中设置 Hook:InjectExePath";
            return false;
        }

        var weixin = opts.WeixinExePath?.Trim();
        var dll = opts.InjectDllPath?.Trim();
        if (string.IsNullOrEmpty(weixin) || !File.Exists(weixin))
        {
            error = "未找到微信路径 Hook:WeixinExePath";
            return false;
        }

        if (string.IsNullOrEmpty(dll) || !File.Exists(dll))
        {
            error = "未找到 Hook DLL 路径 Hook:InjectDllPath";
            return false;
        }

        if (!bypassCooldown && !CanLaunchAgain(TimeSpan.FromSeconds(45)))
        {
            error = "inject 启动冷却中";
            return false;
        }

        var activePort = ResolveActiveTcpPort();
        var json = HookInjectArgsBuilder.Build(opts, activePort);

        var psi = new ProcessStartInfo
        {
            FileName = injectExe,
            Arguments = $"\"{weixin}\" \"{dll}\" \"{json}\"",
            WorkingDirectory = Path.GetDirectoryName(injectExe) ?? dataPaths.ExeDirectory,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        try
        {
            Process.Start(psi);
            _lastLaunchAt = DateTimeOffset.UtcNow;
            logger.LogInformation("已启动 inject：{Exe} tcp_port={Port}", injectExe, activePort);
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            logger.LogWarning(ex, "启动 inject 失败");
            return false;
        }
    }

    public int ResolveActiveTcpPort()
    {
        var configured = options.Value.TcpPort;
        var active = tcpListenState.ActivePort;
        return active > 0 ? active : configured;
    }

    public bool CanLaunchAgain(TimeSpan cooldown) =>
        DateTimeOffset.UtcNow - _lastLaunchAt >= cooldown;

    public static bool IsWeChatRunning(string? weixinExePath)
    {
        if (string.IsNullOrWhiteSpace(weixinExePath))
            return false;
        var name = Path.GetFileNameWithoutExtension(weixinExePath.Trim());
        if (string.IsNullOrEmpty(name))
            return false;
        return Process.GetProcessesByName(name).Length > 0;
    }

    private string? ResolveExecutable(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return null;

        var trimmed = path.Trim().Trim('"');
        if (Path.IsPathRooted(trimmed) && File.Exists(trimmed))
            return Path.GetFullPath(trimmed);

        var underExe = Path.Combine(dataPaths.ExeDirectory, trimmed);
        if (File.Exists(underExe))
            return Path.GetFullPath(underExe);

        var dllPath = options.Value.InjectDllPath?.Trim().Trim('"');
        if (!string.IsNullOrEmpty(dllPath))
        {
            var dllDir = Path.GetDirectoryName(Path.GetFullPath(dllPath));
            if (!string.IsNullOrEmpty(dllDir))
            {
                var fileName = Path.GetFileName(trimmed);
                var besideDll = Path.Combine(dllDir, fileName);
                if (File.Exists(besideDll))
                    return Path.GetFullPath(besideDll);

                foreach (var candidate in new[] { "x64 inject.exe", "inject.exe" })
                {
                    var alt = Path.Combine(dllDir, candidate);
                    if (File.Exists(alt))
                        return Path.GetFullPath(alt);
                }
            }
        }

        if (File.Exists(trimmed))
            return Path.GetFullPath(trimmed);

        return null;
    }
}
