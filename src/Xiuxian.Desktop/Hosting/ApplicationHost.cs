using System.IO;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Game.Commands;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Configuration;
using Xiuxian.Infrastructure.Hosting;
using Xiuxian.Infrastructure.Logging;
using Xiuxian.Infrastructure.Paths;
using Xiuxian.WeChat;
using Xiuxian.WeChat.Endpoints;

namespace Xiuxian.Desktop.Hosting;

public sealed class ApplicationHost : IAsyncDisposable
{
    private WebApplication? _webApp;

    public DataPaths DataPaths { get; private set; } = null!;
    public ConnectionState ConnectionState { get; private set; } = null!;
    public ChannelLogBroadcaster LogBroadcaster { get; private set; } = null!;
    public IConfiguration Configuration { get; private set; } = null!;

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        DataPaths = new DataPaths();
        DataPaths.EnsureCreated();

        LoadConfiguration();

        LogBroadcaster = new ChannelLogBroadcaster();
        Log.Logger = SerilogBootstrap.CreateLogger(DataPaths, LogBroadcaster);

        var listenUrl = Configuration["Hook:CallbackListenUrl"] ?? "http://127.0.0.1:5000";
        Environment.SetEnvironmentVariable("ASPNETCORE_URLS", listenUrl);

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ContentRootPath = DataPaths.ExeDirectory,
            Args = Array.Empty<string>()
        });

        builder.Configuration.AddConfiguration(Configuration);

        builder.Services.AddSingleton(DataPaths);
        builder.Services.AddSingleton(LogBroadcaster);
        builder.Services.AddSingleton<ILogBroadcaster>(sp => sp.GetRequiredService<ChannelLogBroadcaster>());
        builder.Services.AddSingleton<ConnectionState>();
        builder.Services.Configure<HookOptions>(Configuration.GetSection(HookOptions.SectionName));

        builder.Services.AddHttpClient("HookApi", c =>
        {
            c.BaseAddress = new Uri((Configuration["Hook:HookApiBaseUrl"] ?? "http://127.0.0.1:19088").TrimEnd('/') + "/");
            c.Timeout = TimeSpan.FromSeconds(30);
        });
        builder.Services.AddHttpClient("HookProbe", c =>
        {
            c.Timeout = TimeSpan.FromSeconds(3);
        });

        builder.Services.AddXiuxianDatabase(DataPaths);
        builder.Services.AddXiuxianWeChat();
        builder.Services.AddXiuxianContent();
        builder.Services.AddXiuxianGameCore();
        builder.Services.AddXiuxianCommands();

        builder.Services.AddHostedService<HookConnectionMonitor>();

        _webApp = builder.Build();
        ConnectionState = _webApp.Services.GetRequiredService<ConnectionState>();

        var recvPath = Configuration["Hook:RecvMsgPath"] ?? "/api/recvMsg";
        _webApp.MapRecvMsg(recvPath);

        await _webApp.StartAsync(cancellationToken);
        ConnectionState.SetStatus(HookConnectionStatus.CallbackReady);
        Log.Information("回调服务已启动 {Url}{Path}", Configuration["Hook:CallbackListenUrl"], recvPath);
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
