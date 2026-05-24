using Xiuxian.Game.Abstractions.Messages;

namespace Xiuxian.Game.Abstractions.WeChat;

public interface IWeChatSender
{
    Task SendAsync(OutboundMessage message, CancellationToken cancellationToken = default);
}
