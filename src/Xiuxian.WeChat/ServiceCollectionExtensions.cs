using Microsoft.Extensions.DependencyInjection;
using Xiuxian.Game.Abstractions.Pipeline;
using Xiuxian.Game.Abstractions.WeChat;
using Xiuxian.WeChat.Pipeline;
using Xiuxian.WeChat.Sending;

namespace Xiuxian.WeChat;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddXiuxianWeChat(this IServiceCollection services)
    {
        services.AddSingleton<IMessagePipeline, MessagePipeline>();
        services.AddHostedService(sp => (MessagePipeline)sp.GetRequiredService<IMessagePipeline>());
        services.AddSingleton<IWeChatSender, HookWeChatSender>();
        return services;
    }
}
