using System.Net;
using System.Net.Sockets;

namespace Xiuxian.WeChat.Inbound;

/// <summary>
/// 判断 61108 应由本程序监听（inject 连入）还是主动连接 Hook（Hook 已占用端口）。
/// </summary>
public static class HookTcpInboundRoleResolver
{
    /// <summary>
    /// inject 标准：本程序监听 61108，Hook 连入推送。61108 被占时仅当显式开启才改为主动连接（多数情况下连接收不到消息）。
    /// </summary>
    public static HookTcpInboundRole Resolve(string address, int port, bool connectWhenPortBusy)
    {
        if (CanBind(address, port))
            return HookTcpInboundRole.Listen;

        if (connectWhenPortBusy && CanConnect(address, port))
            return HookTcpInboundRole.Connect;

        return HookTcpInboundRole.Listen;
    }

    private static bool CanBind(string address, int port)
    {
        TcpListener? listener = null;
        try
        {
            listener = new TcpListener(IPAddress.Parse(address), port);
            listener.Start();
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
        finally
        {
            listener?.Stop();
        }
    }

    private static bool CanConnect(string address, int port)
    {
        try
        {
            using var client = new TcpClient();
            var task = client.ConnectAsync(address, port);
            if (!task.Wait(TimeSpan.FromMilliseconds(800)))
                return false;
            return client.Connected;
        }
        catch
        {
            return false;
        }
    }
}
