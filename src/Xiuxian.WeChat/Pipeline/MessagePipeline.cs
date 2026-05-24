using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Game.Abstractions.Messages;
using Xiuxian.Game.Abstractions.Pipeline;
using Xiuxian.Game.Abstractions.WeChat;

namespace Xiuxian.WeChat.Pipeline;

public sealed class MessagePipeline(
    IServiceScopeFactory scopeFactory,
    IWeChatSender sender,
    ILogBroadcaster logBroadcaster,
    ILogger<MessagePipeline> logger) : IMessagePipeline, IHostedService
{
    private readonly Channel<InboundMessage> _queue = Channel.CreateBounded<InboundMessage>(
        new BoundedChannelOptions(5000) { FullMode = BoundedChannelFullMode.Wait });

    private CancellationTokenSource? _cts;
    private Task? _worker;

    public async ValueTask EnqueueAsync(InboundMessage message, CancellationToken cancellationToken = default)
    {
        await _queue.Writer.WriteAsync(message, cancellationToken);
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _worker = Task.Run(() => ProcessLoopAsync(_cts.Token), CancellationToken.None);
        return Task.CompletedTask;
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        _queue.Writer.TryComplete();
        _cts?.Cancel();
        if (_worker is not null)
            await Task.WhenAny(_worker, Task.Delay(TimeSpan.FromSeconds(5), cancellationToken));
    }

    private async Task ProcessLoopAsync(CancellationToken cancellationToken)
    {
        await foreach (var message in _queue.Reader.ReadAllAsync(cancellationToken))
        {
            try
            {
                await ProcessOneAsync(message, cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "处理消息失败 MessageId={MessageId}", message.MessageId);
                logBroadcaster.Publish(new LogEntry(
                    DateTimeOffset.UtcNow,
                    LogCategory.Game,
                    "ERROR",
                    $"处理失败: {ex.Message}",
                    ex.ToString()));
            }
        }
    }

    private async Task ProcessOneAsync(InboundMessage message, CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var router = scope.ServiceProvider.GetRequiredService<ICommandRouter>();

        logBroadcaster.Publish(new LogEntry(
            DateTimeOffset.UtcNow,
            LogCategory.Game,
            "INFO",
            $"指令入站 [{message.SenderNick ?? message.SenderWxId}]: {message.Text}"));

        var (command, args) = CommandTextParser.Parse(message.Text);
        var context = new CommandContext
        {
            Message = message,
            CommandName = command,
            Args = args
        };

        var result = await router.DispatchAsync(context, cancellationToken);
        if (result is { Handled: true, ReplyText: not null })
        {
            await sender.SendAsync(new OutboundMessage
            {
                ChatId = message.ChatId,
                Text = result.ReplyText
            }, cancellationToken);
        }
    }
}

internal static class CommandTextParser
{
    public static (string Command, IReadOnlyList<string> Args) Parse(string text)
    {
        text = text.Trim();
        if (text.StartsWith('【') && text.Contains('】'))
        {
            var end = text.IndexOf('】');
            var inner = text[1..end];
            return SplitCommand(inner);
        }

        return SplitCommand(text);
    }

    private static (string, IReadOnlyList<string>) SplitCommand(string inner)
    {
        var parts = inner.Split('#', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return ("", Array.Empty<string>());
        var cmd = parts[0];
        var args = parts.Length > 1 ? parts[1..] : Array.Empty<string>();
        return (cmd, args);
    }
}
