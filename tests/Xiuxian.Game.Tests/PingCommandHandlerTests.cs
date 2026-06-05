using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Messages;
using Xiuxian.Game.Commands.Handlers;
using Xiuxian.Infrastructure.Bot;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class PingCommandHandlerTests
{
    [Fact]
    public async Task HandleAsync_BoundGroup_ReturnsBoundTag()
    {
        var store = NewStore();
        const string room = "57794682481@chatroom";
        store.BindGroup(room, "测试群");

        var handler = new PingCommandHandler(store);
        var result = await handler.HandleAsync(BoundContext(room), CancellationToken.None);

        Assert.True(result.Handled);
        Assert.Equal("@一抹淡枫\n🍀我在线 [绑定]", result.ReplyText);
    }

    [Fact]
    public async Task HandleAsync_UnboundGroup_ReturnsUnboundTag()
    {
        var store = NewStore();
        store.BindGroup("other@chatroom", "其它群");

        var handler = new PingCommandHandler(store);
        var result = await handler.HandleAsync(BoundContext("57794682481@chatroom"), CancellationToken.None);

        Assert.True(result.Handled);
        Assert.Equal("@一抹淡枫\n🍀我在线 [非绑定]", result.ReplyText);
    }

    [Fact]
    public async Task HandleAsync_NoBoundGroupsConfigured_ReturnsUnboundTag()
    {
        var handler = new PingCommandHandler(NewStore());
        var result = await handler.HandleAsync(BoundContext("57794682481@chatroom"), CancellationToken.None);

        Assert.True(result.Handled);
        Assert.Equal("@一抹淡枫\n🍀我在线 [非绑定]", result.ReplyText);
    }

    private static BotSettingsStore NewStore()
    {
        var root = Path.Combine(Path.GetTempPath(), "xiuxian-test-" + Guid.NewGuid().ToString("N"));
        var store = new BotSettingsStore(new DataPaths(root));
        store.Load();
        return store;
    }

    private static CommandContext BoundContext(string chatId) =>
        new()
        {
            CommandName = "ping",
            Message = new InboundMessage
            {
                MessageId = "m1",
                ChatId = chatId,
                SenderWxId = "wxid_test",
                SenderNick = "一抹淡枫",
                Text = "ping",
                IsGroup = true
            }
        };
}
