using Serilog;
using Serilog.Events;
using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Infrastructure.Paths;

namespace Xiuxian.Infrastructure.Logging;

public static class SerilogBootstrap
{
    private const long FiftyMb = 52_428_800;

    public static ILogger CreateLogger(DataPaths paths, ILogBroadcaster broadcaster)
    {
        Directory.CreateDirectory(paths.LogsDir);
        paths.WriteLogsReadme();

        var appLog = Path.Combine(paths.LogsDir, "xiuxian-.log");
        var hookLog = Path.Combine(paths.LogsDir, "hook-.log");

        return new LoggerConfiguration()
            .MinimumLevel.Debug()
            .Enrich.FromLogContext()
            .WriteTo.File(
                appLog,
                rollingInterval: RollingInterval.Day,
                rollOnFileSizeLimit: true,
                fileSizeLimitBytes: FiftyMb,
                retainedFileCountLimit: 60,
                shared: true,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
            .WriteTo.Logger(lc => lc
                .Filter.ByIncludingOnly(e =>
                    e.Properties.TryGetValue("Category", out var v) &&
                    v.ToString().Contains("Hook", StringComparison.OrdinalIgnoreCase))
                .WriteTo.File(
                    hookLog,
                    rollingInterval: RollingInterval.Day,
                    fileSizeLimitBytes: FiftyMb,
                    retainedFileCountLimit: 30,
                    shared: true,
                    outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {Message:lj}{NewLine}{Exception}"))
            .WriteTo.Sink(new UiBroadcastSink(broadcaster), LogEventLevel.Information)
            .CreateLogger();
    }
}

internal sealed class UiBroadcastSink(ILogBroadcaster broadcaster) : Serilog.Core.ILogEventSink
{
    public void Emit(Serilog.Events.LogEvent logEvent)
    {
        var category = LogCategory.System;
        if (logEvent.Properties.TryGetValue("Category", out var catVal))
        {
            var s = catVal.ToString().Trim('"');
            if (Enum.TryParse<LogCategory>(s, true, out var parsed))
                category = parsed;
        }

        if (category is LogCategory.HookRecv or LogCategory.HookSend)
            return;

        var msg = logEvent.RenderMessage();
        if (logEvent.Exception is not null)
            msg += " | " + logEvent.Exception.Message;

        broadcaster.Publish(new LogEntry(
            logEvent.Timestamp,
            category,
            logEvent.Level.ToString(),
            LogDisplayHelper.Truncate(msg, LogDisplayHelper.MaxUiMessageChars),
            null));
    }
}
