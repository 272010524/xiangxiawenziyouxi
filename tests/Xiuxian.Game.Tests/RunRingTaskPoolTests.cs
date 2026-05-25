using System.Text.Json;
using Xunit;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.RunRing;

namespace Xiuxian.Game.Tests;

public sealed class RunRingTaskPoolTests
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    [Fact]
    public void TaskPool_AllTypes_AreImplemented()
    {
        var cfg = LoadRunRing();
        var types = cfg.TaskPool.Select(t => t.Type).Distinct().ToList();
        foreach (var type in types)
            Assert.True(RunRingTaskTypes.Implemented.Contains(type), $"未实现的任务类型：{type}");
    }

    [Fact]
    public void TaskPool_SubmitItems_ExistInItemsJson()
    {
        var cfg = LoadRunRing();
        var itemsPath = Path.Combine(RepoPaths.FindGameConfigDir(), "items.json");
        using var itemsDoc = JsonDocument.Parse(File.ReadAllText(itemsPath));
        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var arr = itemsDoc.RootElement.TryGetProperty("items", out var itemsEl)
            ? itemsEl
            : itemsDoc.RootElement;
        foreach (var el in arr.EnumerateArray())
        {
            if (el.TryGetProperty("key", out var k))
                keys.Add(k.GetString() ?? "");
        }

        var missing = cfg.TaskPool
            .Where(t => t.Type == RunRingTaskTypes.SubmitItem && !string.IsNullOrEmpty(t.Item))
            .Select(t => t.Item!)
            .Distinct()
            .Where(k => !keys.Contains(k))
            .ToList();

        Assert.Empty(missing);
    }

    [Fact]
    public void TaskPool_Covers_ProductDesign_Categories()
    {
        var cfg = LoadRunRing();
        var types = cfg.TaskPool.Select(t => t.Type).ToHashSet(StringComparer.Ordinal);
        Assert.Contains(RunRingTaskTypes.MapTaofa, types);
        Assert.Contains(RunRingTaskTypes.RefineOnce, types);
        Assert.Contains(RunRingTaskTypes.SubmitEquipment, types);
        Assert.Contains(cfg.TaskPool, t => t is { Type: RunRingTaskTypes.SubmitItem, Item: "xilian_shi" });
        Assert.Contains(cfg.TaskPool, t => t is { Type: RunRingTaskTypes.SubmitItem, Item: "fubenlingpai" });
        Assert.Contains(cfg.TaskPool, t => t is { Type: RunRingTaskTypes.SubmitItem, Item: "xianhua" });
    }

    private static RunRingConfigFile LoadRunRing()
    {
        var path = Path.Combine(RepoPaths.FindGameConfigDir(), "run_ring.json");
        return JsonSerializer.Deserialize<RunRingConfigFile>(File.ReadAllText(path), JsonOptions)!;
    }
}
