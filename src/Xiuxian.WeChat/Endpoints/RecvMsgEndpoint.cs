using System.Text;

using Microsoft.AspNetCore.Builder;

using Microsoft.AspNetCore.Http;

using Microsoft.AspNetCore.Routing;

using Microsoft.Extensions.DependencyInjection;

using Xiuxian.WeChat.Inbound;
using Xiuxian.Game.Abstractions.Pipeline;



namespace Xiuxian.WeChat.Endpoints;



public static class RecvMsgEndpoint

{

    public static void MapRecvMsg(this IEndpointRouteBuilder routes, string path = "/api/recvMsg")

    {

        routes.MapMethods(path, ["GET", "HEAD"], () =>

            Results.Ok(new { ok = true, service = "Xiuxian", method = "callback" }));



        routes.MapMethods(path, ["POST", "PUT", "PATCH"], (Delegate)HandleAsync);



        // Hook 文档中的各类 PUT 推送路径

        foreach (var hookPath in KnownHookPaths)

            routes.MapMethods(hookPath, ["POST", "PUT", "PATCH"], (Delegate)HandleAsync);



        // 任意未知路径的 POST/PUT/PATCH 也记录（防止 Hook 打到非标准路径）

        routes.MapMethods("/{**hookPath}", ["POST", "PUT", "PATCH"], (Delegate)HandleAsync);

    }



    private static readonly string[] KnownHookPaths =

    [

        "/主动推送的群聊消息",

        "/主动推送的私聊消息",

        "/个人发送文本消息回调",

        "/个人发送图片消息回调",

        "/个人发送文件/卡片/小程序/等等xml回调",

        "/窗口切换事件回调",

        "/群成员进群回调",

        "/群成员退群回调",

        "/主动推送的"

    ];



    private static async Task<IResult> HandleAsync(HttpContext http)

    {

        using var reader = new StreamReader(http.Request.Body, Encoding.UTF8);

        var raw = await reader.ReadToEndAsync(http.RequestAborted);



        var path = http.Request.Path.Value ?? "/";

        var channel = $"HTTP {http.Request.Method}";



        var processor = http.RequestServices.GetRequiredService<HookInboundProcessor>();
        var diagnostics = http.RequestServices.GetService<IHookPipelineDiagnostics>();
        diagnostics?.Record(new HookPipelineEvent(DateTimeOffset.UtcNow, "http", "in", "received", channel, path));

        await processor.ProcessAsync(raw, channel, path, http.RequestAborted);



        return Results.Ok(new { ok = true });

    }

}

