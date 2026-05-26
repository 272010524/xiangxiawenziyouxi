using System.Text;
using System.Collections.Generic;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Inventory;

namespace Xiuxian.Game.Core.LifeSkills;

internal static class HerbAreaFormatter
{
    public static string FormatAreaList(IReadOnlyList<GatheringArea> areas)
    {
        var blocks = areas.OrderBy(a => a.Id).Select(a =>
            $"{a.Id}.{a.Name}\n需等级（{a.MinLevel}）采药等级：{a.MinHerbLevel}\n出现:{a.AppearHint}");
        return $"""
            ====⛏采药区域⛏====
            {string.Join("\n\n", blocks)}
            =================
            发送【移动采药#编号】进入地图
            """;
    }

    public static string FormatAreaDetail(GatheringArea area, Dictionary<string, int> inv, GameConfigStore config)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"====⛏{area.Name}⛏====");
        sb.AppendLine($"{area.YieldLabel}:{area.YieldPerHour}/小时");
        if (!area.UseGroupSeparators)
            sb.AppendLine();

        string? lastGroup = null;
        var slot = GetGlobalSlotStart(area, config.Herbs.Areas);
        foreach (var drop in area.Drops)
        {
            if (!string.Equals(drop.Group, lastGroup, StringComparison.Ordinal))
            {
                if (area.UseGroupSeparators)
                    sb.AppendLine("-----------------");
                if (!string.IsNullOrWhiteSpace(drop.Group))
                    sb.AppendLine(drop.Group);
                lastGroup = drop.Group;
            }

            var name = config.GetItemName(drop.Item);
            if (!string.IsNullOrWhiteSpace(drop.DisplayName))
                name = drop.DisplayName;
            var count = InventoryHelper.Get(inv, drop.Item);
            sb.AppendLine($"{slot}.{name}:{count}个");
            slot++;
        }

        sb.AppendLine("=================");
        sb.AppendLine("【采药#编号】挖掘对应编号的药材");
        return sb.ToString().TrimEnd();
    }

    public static int GetGlobalSlotStart(GatheringArea area, IReadOnlyList<GatheringArea> allAreas)
    {
        var slot = 1;
        foreach (var a in allAreas.OrderBy(x => x.Id))
        {
            if (a.Id == area.Id)
                return slot;
            slot += a.Drops.Count;
        }

        return slot;
    }

    public static bool TryResolveGlobalSlot(
        int globalSlot,
        IReadOnlyList<GatheringArea> allAreas,
        out GatheringArea area,
        out int localSlot)
    {
        var slot = 1;
        foreach (var a in allAreas.OrderBy(x => x.Id))
        {
            for (var i = 0; i < a.Drops.Count; i++)
            {
                if (slot == globalSlot)
                {
                    area = a;
                    localSlot = i + 1;
                    return true;
                }

                slot++;
            }
        }

        area = null!;
        localSlot = 0;
        return false;
    }
}
