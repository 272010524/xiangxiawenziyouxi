using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Threading;
using Xiuxian.Desktop.Hosting;
using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Infrastructure.Hosting;

namespace Xiuxian.Desktop.ViewModels;

public sealed class MainViewModel : IDisposable
{
    private readonly ApplicationHost _host;
    private readonly Dispatcher _dispatcher;
    private CancellationTokenSource? _logCts;

    public ObservableCollection<LogLineViewModel> LogLines { get; } = new();

    public string ConnectionStatusText { get; private set; } = "启动中…";
    public string CallbackUrl { get; private set; } = "";
    public string HookApiUrl { get; private set; } = "";
    public string LastCallbackText { get; private set; } = "-";
    public string InjectCommandText { get; private set; } = "";

    public event Action? StatusUpdated;

    public MainViewModel(ApplicationHost host, Dispatcher dispatcher)
    {
        _host = host;
        _dispatcher = dispatcher;
        CallbackUrl = (_host.Configuration["Hook:CallbackListenUrl"] ?? "") +
                      (_host.Configuration["Hook:RecvMsgPath"] ?? "/api/recvMsg");
        HookApiUrl = _host.Configuration["Hook:HookApiBaseUrl"] ?? "";
        InjectCommandText = BuildInjectCommand();
        _host.ConnectionState.Changed += OnConnectionChanged;
        OnConnectionChanged();
    }

    public async Task InitializeAsync()
    {
        _logCts = new CancellationTokenSource();
        _ = Task.Run(() => PumpLogsAsync(_logCts.Token));
    }

    public void ClearLogs()
    {
        _dispatcher.Invoke(() => LogLines.Clear());
    }

    public void CopyInjectCommand()
    {
        Clipboard.SetText(InjectCommandText);
    }

    private void OnConnectionChanged()
    {
        var s = _host.ConnectionState;
        ConnectionStatusText = s.Status switch
        {
            HookConnectionStatus.FullyConnected => "● 已连接（回调+Hook API）",
            HookConnectionStatus.HookApiOnline => "● Hook API 在线（等待消息回调）",
            HookConnectionStatus.CallbackReady => "● 本机回调服务就绪",
            HookConnectionStatus.Disconnected => "○ Hook API 离线",
            _ => "… 检测中"
        };
        LastCallbackText = s.LastCallbackAt?.ToLocalTime().ToString("HH:mm:ss") ?? "-";
        StatusUpdated?.Invoke();
    }

    private async Task PumpLogsAsync(CancellationToken cancellationToken)
    {
        await foreach (var entry in _host.LogBroadcaster.SubscribeAsync(cancellationToken))
        {
            var line = new LogLineViewModel(entry);
            _dispatcher.Invoke(() =>
            {
                LogLines.Insert(0, line);
                const int max = 5000;
                while (LogLines.Count > max)
                    LogLines.RemoveAt(LogLines.Count - 1);
            }, DispatcherPriority.Background);
        }
    }

    private string BuildInjectCommand()
    {
        var inject = _host.Configuration["Hook:InjectExePath"] ?? "x64 inject.exe";
        var weixin = _host.Configuration["Hook:WeixinExePath"] ?? "";
        var dll = _host.Configuration["Hook:InjectDllPath"] ?? "";
        var json = _host.Configuration["Hook:InjectJsonArgs"] ?? "";
        return $"\"{inject}\" \"{weixin}\" \"{dll}\" \"{json}\"";
    }

    public void Dispose()
    {
        _host.ConnectionState.Changed -= OnConnectionChanged;
        _logCts?.Cancel();
    }
}

public sealed class LogLineViewModel
{
    public LogLineViewModel(LogEntry entry)
    {
        Time = entry.Timestamp.ToLocalTime().ToString("HH:mm:ss.fff");
        Category = entry.Category.ToString();
        Level = entry.Level;
        Message = entry.Message;
        Detail = entry.Detail;
    }

    public string Time { get; }
    public string Category { get; }
    public string Level { get; }
    public string Message { get; }
    public string? Detail { get; }
    public bool HasDetail => !string.IsNullOrEmpty(Detail);
}
