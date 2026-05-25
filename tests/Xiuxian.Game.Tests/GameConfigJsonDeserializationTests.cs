using System.Text.Json;
using Xunit;
using Xiuxian.Game.Content.Admin;
using Xiuxian.Game.Content.Models;

namespace Xiuxian.Game.Tests;

public sealed class GameConfigJsonDeserializationTests
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    [Theory]
    [MemberData(nameof(RegisteredConfigFiles))]
    public void Deserialize_RegisteredGameJson_DoesNotThrow(string fileName, Type modelType)
    {
        var path = Path.Combine(RepoPaths.FindGameConfigDir(), fileName);
        if (!File.Exists(path))
        {
            // commands.json 等可能仅运行时生成
            return;
        }

        var json = File.ReadAllText(path);
        var model = JsonSerializer.Deserialize(json, modelType, JsonOptions);
        Assert.NotNull(model);
    }

    [Fact]
    public void Registry_ContainsActivityScheduleAndCommands()
    {
        Assert.True(GameConfigTypeRegistry.TryGet("commands.json", out _, out var t1));
        Assert.Equal(typeof(CommandsConfigFile), t1);
        Assert.True(GameConfigTypeRegistry.TryGet("activity_schedule.json", out _, out var t2));
        Assert.Equal(typeof(ActivityScheduleConfigFile), t2);
    }

    public static IEnumerable<object[]> RegisteredConfigFiles()
    {
        foreach (var kv in GameConfigTypeRegistry.All)
            yield return new object[] { kv.Key, kv.Value.ModelType };
    }
}
