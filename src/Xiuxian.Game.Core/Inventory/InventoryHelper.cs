using System.Text.Json;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Inventory;

public static class InventoryHelper
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public static Dictionary<string, int> Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new Dictionary<string, int>();
        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, int>>(json, JsonOpts) ?? new();
        }
        catch
        {
            return new Dictionary<string, int>();
        }
    }

    public static string Serialize(Dictionary<string, int> dict) =>
        JsonSerializer.Serialize(dict, JsonOpts);

    public static int Get(Dictionary<string, int> inv, string key) =>
        inv.TryGetValue(key, out var c) ? c : 0;

    public static bool TryConsume(Dictionary<string, int> inv, Dictionary<string, int> cost)
    {
        foreach (var (k, need) in cost)
        {
            if (Get(inv, k) < need) return false;
        }
        foreach (var (k, need) in cost)
            inv[k] = Get(inv, k) - need;
        return true;
    }

    public static void Add(Dictionary<string, int> inv, string key, int count)
    {
        inv[key] = Get(inv, key) + count;
    }

    public static bool TryRemove(Dictionary<string, int> inv, string key, int count)
    {
        if (Get(inv, key) < count) return false;
        var left = Get(inv, key) - count;
        if (left <= 0) inv.Remove(key);
        else inv[key] = left;
        return true;
    }

    public static void Save(PlayerEntity p, Dictionary<string, int> inv) =>
        p.InventoryJson = Serialize(inv);
}
