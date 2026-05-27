using Xiuxian.Infrastructure.Bot;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class PerformanceHotPathTests
{
    [Fact]
    public void BotSettings_NoteSeenChatRoom_DoesNotNotifyRepeatedUnchangedGroup()
    {
        var root = Path.Combine(Path.GetTempPath(), "xiuxian-botsettings-" + Guid.NewGuid().ToString("N"));
        try
        {
            var paths = new DataPaths(root);
            paths.EnsureCreated();
            var store = new BotSettingsStore(paths);
            var changedCount = 0;
            store.Changed += () => changedCount++;

            store.NoteSeenChatRoom("123@chatroom", "测试群");
            store.NoteSeenChatRoom("123@chatroom", "测试群");
            store.NoteSeenChatRoom("123@chatroom", "测试群");

            Assert.Equal(1, changedCount);
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }
}
