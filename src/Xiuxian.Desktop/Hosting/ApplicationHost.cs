using System.IO;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Game.Commands;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core;
using Xiuxian.Infrastructure.Bot;
using Xiuxian.Game.Abstractions.Admin;
using Xiuxian.Infrastructure.Admin;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Configuration;
using Xiuxian.Infrastructure.Hosting;
using Xiuxian.Infrastructure.Logging;
using Xiuxian.Infrastructure.Paths;
using Xiuxian.Infrastructure.Security;
using Xiuxian.WeChat;
using Xiuxian.WeChat.Endpoints;
using Xiuxian.WeChat.Inbound;

namespace Xiuxian.Desktop.Hosting;

public sealed class ApplicationHost : IAsyncDisposable
{
    private WebApplication? _webApp;

    public DataPaths DataPaths { get; private set; } = null!;
    public ConnectionState ConnectionState { get; private set; } = null!;
    public ChannelLogBroadcaster LogBroadcaster { get; private set; } = null!;
    public IConfiguration Configuration { get; private set; } = null!;
    public IServiceProvider? Services => _webApp?.Services;
    public BotSettingsStore BotSettings { get; private set; } = null!;

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        DataPaths = new DataPaths();
        EmbeddedDataBootstrap.EnsureDefaultData(DataPaths);

        LoadConfiguration();

        var uiMaxEntries = Configuration.GetSection(LoggingOptions.SectionName).GetValue<int?>(nameof(LoggingOptions.UiMaxEntries)) ?? 500;
        uiMaxEntries = Math.Clamp(uiMaxEntries, 100, 2000);
        LogBroadcaster = new ChannelLogBroadcaster(Math.Max(ChannelLogBroadcaster.DefaultRecentCap, uiMaxEntries + 100));
        Log.Logger = SerilogBootstrap.CreateLogger(DataPaths, LogBroadcaster);

        BotSettings = new BotSettingsStore(DataPaths);
        BotSettings.Load();

        var configuredListen = Configuration["Hook:CallbackListenUrl"] ?? "http://127.0.0.1:5000";
        var listenUrl = LoopbackUrlEnforcer.EnforceListenUrl(configuredListen);
        if (!string.Equals(configuredListen.Trim(), listenUrl, StringComparison.OrdinalIgnoreCase))
            Log.Warning("Hook:CallbackListenUrl 已强制改为本机回环 {Url}（原配置 {Original} 不允许）", listenUrl, configuredListen);

        Environment.SetEnvironmentVariable("ASPNETCORE_URLS", listenUrl);

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ContentRootPath = DataPaths.ExeDirectory,
            Args = Array.Empty<string>()
        });

        builder.Configuration.AddConfiguration(Configuration);
        builder.Services.Configure<KestrelServerOptions>(options =>
        {
            options.Limits.MaxRequestBodySize = LoopbackUrlEnforcer.DefaultMaxRequestBodyBytes;
        });

        builder.Services.AddSingleton(DataPaths);
        builder.Services.AddSingleton<IGameConfigEditorService, GameConfigEditorService>();
        builder.Services.AddSingleton(BotSettings);
        builder.Services.AddSingleton(LogBroadcaster);
        builder.Services.AddSingleton<ILogBroadcaster>(sp => sp.GetRequiredService<ChannelLogBroadcaster>());
        builder.Services.AddSingleton<ConnectionState>();
        builder.Services.Configure<HookOptions>(Configuration.GetSection(HookOptions.SectionName));
        builder.Services.PostConfigure<HookOptions>(o =>
        {
            HookInjectArgsBuilder.AlignReceiveModeWithInjectArgs(o);
            o.CallbackListenUrl = LoopbackUrlEnforcer.EnforceListenUrl(o.CallbackListenUrl);
            if (LoopbackUrlEnforcer.IsDangerousOrNonLoopbackHost(o.TcpListenAddress))
                o.TcpListenAddress = LoopbackUrlEnforcer.LoopbackHost;

            var refreshRaw = Configuration["Hook:AutoRefreshInject"];
            if (string.IsNullOrWhiteSpace(refreshRaw))
                o.AutoRefreshInject = true;
            else
                o.AutoRefreshInject = string.Equals(refreshRaw, "true", StringComparison.OrdinalIgnoreCase);
        });

        builder.Services.AddHttpClient("HookApi", c =>
        {
            c.BaseAddress = new Uri((Configuration["Hook:HookApiBaseUrl"] ?? "http://127.0.0.1:19088").TrimEnd('/') + "/");
            c.Timeout = TimeSpan.FromSeconds(30);
        });
        builder.Services.AddHttpClient("HookProbe", c =>
        {
            c.Timeout = TimeSpan.FromSeconds(3);
        });

        builder.Services.AddXiuxianDatabase(DataPaths, Configuration);
        builder.Services.AddXiuxianWeChat();
        builder.Services.AddXiuxianContent();
        builder.Services.AddXiuxianGameCore();
        builder.Services.AddXiuxianCommands();

        builder.Services.AddSingleton<HookTcpListenState>();
        builder.Services.AddSingleton<HookInjectLauncher>();
        builder.Services.AddSingleton<HookWechatToolsConfigSync>();
        builder.Services.AddSingleton<HookContactDirectorySync>();
        builder.Services.AddSingleton<HookSessionCoordinator>();
        builder.Services.AddHostedService<HookConnectionMonitor>();
        builder.Services.AddHostedService<HookOrphanTcpRecoveryHostedService>();
        builder.Services.AddHostedService<HookAutoInjectHostedService>();

        _webApp = builder.Build();
        ConnectionState = _webApp.Services.GetRequiredService<ConnectionState>();

        _webApp.UseMiddleware<HookHttpRequestLoggingMiddleware>();

        var recvPath = Configuration["Hook:RecvMsgPath"] ?? "/api/recvMsg";
        var tcpPort = Configuration.GetValue("Hook:TcpPort", 61108);
        _webApp.MapRecvMsg(recvPath);
        var wsPath = Configuration["Hook:WebSocketPath"] ?? "/ws";
        _webApp.MapHookWebSocket(wsPath);
        _webApp.MapLogStream();
        _webApp.MapAdminApi();

        await _webApp.StartAsync(cancellationToken);
        ConnectionState.SetStatus(HookConnectionStatus.CallbackReady);

        var hookOpts = _webApp.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<HookOptions>>().Value;
        await _webApp.Services.GetRequiredService<HookWechatToolsConfigSync>().TryApplyAsync(cancellationToken);
        var recvMode = hookOpts.ReceiveMode;
        var callbackFull = $"{hookOpts.CallbackListenUrl.TrimEnd('/')}{hookOpts.RecvMsgPath}";
        var injectMode = HookInjectArgsBuilder.ReadInjectReciveMode(hookOpts.InjectJsonArgs) ?? "?";
        Log.Information(
            "回调服务已启动 ReceiveMode={Mode} inject.recivemode={InjectMode} HTTP={HttpUrl} HookAPI={HookApi} TCP={TcpPort}",
            recvMode, injectMode, callbackFull, hookOpts.HookApiBaseUrl, tcpPort);
        var httpBase = hookOpts.CallbackListenUrl.TrimEnd('/');
        var wsPathLog = hookOpts.WebSocketPath;
        var injectModeNote = HookInjectRefreshPolicy.ModeDescription(hookOpts);
        LogBroadcaster.Publish(new LogEntry(
            DateTimeOffset.UtcNow,
            LogCategory.System,
            "INFO",
            $"{injectModeNote} | 入站 HTTP {httpBase} | TCP 听 {hookOpts.TcpListenAddress}:{tcpPort} | 发消息 {hookOpts.HookApiBaseUrl}",
            null));
        LogBroadcaster.Publish(new LogEntry(
            DateTimeOffset.UtcNow,
            LogCategory.System,
            "INFO",
            $"健康检查 GET {callbackFull} | Hook config.ini RecvHttpUrl 应为 {httpBase}（无路径）",
            null));
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        if (_webApp is not null)
            await _webApp.StopAsync(cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
        if (_webApp is not null)
            await _webApp.DisposeAsync();
        await Log.CloseAndFlushAsync();
    }

    private void LoadConfiguration()
    {
        if (!File.Exists(DataPaths.ConfigFile))
        {
            var template = Path.Combine(AppContext.BaseDirectory, "data", "assets", "config", "appsettings.json");
            if (File.Exists(template))
            {
                File.Copy(template, DataPaths.ConfigFile, overwrite: false);
            }
        }

        Configuration = new ConfigurationBuilder()
            .SetBasePath(DataPaths.ExeDirectory)
            .AddJsonFile(DataPaths.ConfigFile, optional: true, reloadOnChange: true)
            .Build();
    }

}
