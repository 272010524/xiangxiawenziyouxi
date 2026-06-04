using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xiuxian.Game.Abstractions.Battlefield;
using Xiuxian.Game.Abstractions.Kunlun;
using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Conquest;
using Xiuxian.Game.Abstractions.Combat;
using Xiuxian.Game.Abstractions.Guild;
using Xiuxian.Game.Abstractions.RunRing;
using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Game.Abstractions.Players;
using Xiuxian.Game.Abstractions.Messages;
using Xiuxian.Game.Abstractions.Pipeline;
using Xiuxian.Game.Abstractions.WeChat;
using Xiuxian.Infrastructure.Configuration;
using Xiuxian.WeChat.Parsing;

namespace Xiuxian.WeChat.Pipeline;

public sealed class MessagePipeline(
    IServiceScopeFactory scopeFactory,
    IWeChatSender sender,
    ILogBroadcaster logBroadcaster,
    IHookPipelineDiagnostics diagnostics,
    IOptions<HookOptions> hookOptions,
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
                diagnostics.Record(new HookPipelineEvent(DateTimeOffset.UtcNow, "pipeline", "in", "failed", "MessagePipeline", ex.Message));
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
        if (HookSelfMessageFilter.IsSelfSender(message, hookOptions.Value))
        {
            diagnostics.Record(new HookPipelineEvent(DateTimeOffset.UtcNow, "filter", "in", "dropped", "MessagePipeline", "self-sender"));
            return;
        }

        using var scope = scopeFactory.CreateScope();
        if (!string.IsNullOrEmpty(message.MessageId))
        {
            var dedup = scope.ServiceProvider.GetService<Infrastructure.Dedup.MessageDedupService>();
            if (dedup is not null && !await dedup.TryMarkProcessedAsync(message.MessageId, cancellationToken))
                return;
        }
        var router = scope.ServiceProvider.GetRequiredService<ICommandRouter>();

        logBroadcaster.Publish(new LogEntry(
            DateTimeOffset.UtcNow,
            LogCategory.Game,
            "INFO",
            $"指令入站 [{message.SenderNick ?? message.SenderWxId}]: {message.Text}"));

        var normalized = InboundTextNormalizer.NormalizeForCommand(message);
        var (command, args) = CommandTextParser.Parse(normalized);
        if (string.IsNullOrEmpty(command) && !string.IsNullOrWhiteSpace(normalized))
            (command, args) = (normalized.Trim(), Array.Empty<string>());

        var context = new CommandContext
        {
            Message = message,
            CommandName = command,
            Args = args
        };

        if (!string.IsNullOrEmpty(command))
        {
            var activity = scope.ServiceProvider.GetService<IPlayerActivityService>();
            if (activity is not null)
                await activity.NoteActivityAsync(message.SenderWxId, message.ChatId, cancellationToken);
        }

        var trialCombat = scope.ServiceProvider.GetService<IKunlunTrialCombatService>();
        if (trialCombat is not null && !string.IsNullOrEmpty(command) &&
            await trialCombat.IsTrialLockedAsync(message.SenderWxId, cancellationToken) &&
            !trialCombat.IsAllowedCommandDuringCombat(command))
        {
            await sender.SendAsync(
                OutboundReplyBuilder.ForPlayer(message, "⚔正在昆仑试炼中，无效指令"),
                cancellationToken);
            return;
        }

        var bfCombat = scope.ServiceProvider.GetService<IBattlefieldCombatService>();
        if (bfCombat is not null && !string.IsNullOrEmpty(command) &&
            await bfCombat.IsCombatLockedAsync(message.SenderWxId, cancellationToken) &&
            !bfCombat.IsAllowedCommandDuringCombat(command))
        {
            await sender.SendAsync(
                OutboundReplyBuilder.ForPlayer(message, "⚔正在战斗中，无效指令"),
                cancellationToken);
            return;
        }

        var result = await router.DispatchAsync(context, cancellationToken);
        diagnostics.Record(new HookPipelineEvent(DateTimeOffset.UtcNow, "route", "in", result.Handled ? "success" : "miss", "CommandRouter", context.CommandName));
        string? reply = result is { Handled: true, ReplyText: var routedText } && !string.IsNullOrWhiteSpace(routedText)
            ? routedText
            : null;

        if (reply is null && trialCombat is not null)
        {
            var trialInput = InboundTextNormalizer.ExtractBossCombatInput(normalized) ?? normalized;
            var inTrial = await trialCombat.IsInTrialCombatAsync(message.SenderWxId, cancellationToken);
            if (inTrial && trialCombat.LooksLikeCombatInput(trialInput))
            {
                var (tHandled, tReply) = await trialCombat.TryHandleCombatInputAsync(
                    message.SenderWxId, trialInput, cancellationToken);
                if (tHandled && !string.IsNullOrWhiteSpace(tReply))
                    reply = tReply;
            }
        }

        if (reply is null && bfCombat is not null)
        {
            var bfInput = InboundTextNormalizer.ExtractBossCombatInput(normalized) ?? normalized;
            var inBfCombat = await bfCombat.IsInBattlefieldCombatAsync(message.SenderWxId, cancellationToken);
            if (inBfCombat && bfCombat.LooksLikeBattlefieldCombatInput(bfInput))
            {
                var (bfHandled, bfReply) = await bfCombat.TryHandleCombatInputAsync(
                    message.SenderWxId, bfInput, cancellationToken);
                if (bfHandled && !string.IsNullOrWhiteSpace(bfReply))
                    reply = bfReply;
            }
        }

        if (reply is null)
        {
            var heavenly = scope.ServiceProvider.GetService<IHeavenlyCourtCombatService>();
            if (heavenly is not null &&
                await heavenly.IsInCombatAsync(message.SenderWxId, cancellationToken))
            {
                var combatInput = InboundTextNormalizer.ExtractBossCombatInput(normalized) ?? normalized;
                var (handled, hReply) = await heavenly.TryHandleCombatInputAsync(
                    message.SenderWxId, combatInput, cancellationToken);
                if (handled && !string.IsNullOrEmpty(hReply))
                    reply = hReply;
            }
        }

        if (reply is null)
        {
            var conquestBeast = scope.ServiceProvider.GetService<IConquestBeastParticipationService>();
            if (conquestBeast is not null)
            {
                var inChat = await conquestBeast.HasActiveBattleInChatAsync(message.ChatId, cancellationToken);
                if (inChat)
                {
                    var beastInput = InboundTextNormalizer.ExtractBossCombatInput(normalized) ?? normalized;
                    if (conquestBeast.LooksLikeCombatInput(beastInput))
                    {
                        var (bHandled, bReply) = await conquestBeast.TryHandleCombatInputAsync(
                            message.SenderWxId, message.ChatId, beastInput, cancellationToken);
                        if (bHandled && !string.IsNullOrWhiteSpace(bReply))
                            reply = bReply;
                    }
                }
            }
        }

        if (reply is null)
        {
            var raid = scope.ServiceProvider.GetService<IRunRingRaidService>();
            if (raid is not null &&
                await raid.IsInRaidCombatAsync(message.SenderWxId, cancellationToken))
            {
                var combatInput = InboundTextNormalizer.ExtractBossCombatInput(normalized) ?? normalized;
                var (handled, raidReply) = await raid.TryHandleCombatInputAsync(
                    message.SenderWxId, combatInput, cancellationToken);
                if (handled && !string.IsNullOrEmpty(raidReply))
                    reply = raidReply;
            }
        }

        if (reply is null)
        {
            var combat = scope.ServiceProvider.GetService<IRealtimeCombatService>();
            if (combat is not null)
            {
                if (InboundTextNormalizer.TryParseArenaAt(normalized, out var arenaNick, out var arenaAct))
                {
                    if (await combat.IsInCombatAsync(message.SenderWxId, cancellationToken))
                    {
                        if (!string.IsNullOrWhiteSpace(arenaAct))
                        {
                            var (handled, combatReply) = await combat.TryHandleCombatInputAsync(
                                message.SenderWxId, arenaAct, cancellationToken);
                            if (handled && !string.IsNullOrEmpty(combatReply))
                                reply = combatReply;
                        }
                    }
                    else
                    {
                        var (started, startReply) = await combat.StartArenaFightAsync(
                            message.SenderWxId, arenaNick, cancellationToken);
                        if (started && !string.IsNullOrWhiteSpace(arenaAct))
                        {
                            var (handled, combatReply) = await combat.TryHandleCombatInputAsync(
                                message.SenderWxId, arenaAct, cancellationToken);
                            reply = string.IsNullOrEmpty(combatReply) ? startReply : $"{startReply}\n{combatReply}";
                        }
                        else
                            reply = startReply;
                    }
                }

                if (reply is null &&
                    (await combat.IsInCombatAsync(message.SenderWxId, cancellationToken) ||
                     InboundTextNormalizer.LooksLikeCombatInput(normalized, hookOptions.Value.BotAtKeyword)))
                {
                    var combatInput = InboundTextNormalizer.ExtractBossCombatInput(normalized) ?? normalized;
                    var (handled, combatReply) = await combat.TryHandleCombatInputAsync(
                        message.SenderWxId, combatInput, cancellationToken);
                    if (handled && !string.IsNullOrEmpty(combatReply))
                        reply = combatReply;
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(reply))
        {
            await sender.SendAsync(OutboundReplyBuilder.ForPlayer(message, reply), cancellationToken);
            diagnostics.Record(new HookPipelineEvent(DateTimeOffset.UtcNow, "outbound", "out", "success", "IWeChatSender", reply.Length.ToString()));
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
        var cmd = parts[0].Replace(" ", "").Replace("　", "");
        var args = parts.Length > 1 ? parts[1..] : Array.Empty<string>();
        return (cmd, args);
    }
}
