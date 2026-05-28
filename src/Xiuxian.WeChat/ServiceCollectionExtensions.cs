using Microsoft.Extensions.DependencyInjection;
using Xiuxian.Game.Abstractions.Pipeline;
using Xiuxian.Game.Abstractions.WeChat;
using Xiuxian.WeChat.Inbound;
using Xiuxian.WeChat.Pipeline;
using Xiuxian.WeChat.Sending;

namespace Xiuxian.WeChat;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddXiuxianWeChat(this IServiceCollection services)
    {
        services.AddSingleton<HookTrafficLogger>();
        services.AddSingleton<IHookPipelineDiagnostics, HookPipelineDiagnostics>();
        services.AddSingleton<HookInboundProcessor>();
        services.AddSingleton<IMessagePipeline, MessagePipeline>();
        services.AddHostedService(sp => (MessagePipeline)sp.GetRequiredService<IMessagePipeline>());
        services.AddHostedService<HookTcpInboundHostedService>();
        services.AddHostedService<HookStartupDiagnosticsHostedService>();
        services.AddSingleton<IWeChatSender, HookWeChatSender>();
        return services;
    }
}
