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
        var logPath = Path.Combine(paths.LogsDir, "xiuxian-.log");

        return new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.File(
                logPath,
                rollingInterval: RollingInterval.Infinite,
                rollOnFileSizeLimit: true,
                fileSizeLimitBytes: FiftyMb,
                retainedFileCountLimit: 100,
                shared: true,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
            .WriteTo.Sink(new UiBroadcastSink(broadcaster), LogEventLevel.Debug)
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

        broadcaster.Publish(new LogEntry(
            logEvent.Timestamp,
            category,
            logEvent.Level.ToString(),
            logEvent.RenderMessage(),
            logEvent.Exception?.ToString()));
    }
}
