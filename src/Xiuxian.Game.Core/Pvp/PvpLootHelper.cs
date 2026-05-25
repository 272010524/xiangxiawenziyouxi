using Xiuxian.Game.Core.Equipment;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Pvp;

public static class PvpLootHelper
{
    public static void RecordEnemy(PlayerEntity victim, PlayerEntity killer)
    {
        var flags = PlayerFlagsHelper.Load(victim);
        var prev = flags.Enemies.FirstOrDefault(e => e.WxId == killer.WxId);
        flags.Enemies.RemoveAll(e => e.WxId == killer.WxId);
        flags.Enemies.Insert(0, new PvpEnemyEntry
        {
            WxId = killer.WxId,
            Uid = killer.Id,
            Nick = killer.NickName ?? killer.Id.ToString(),
            KillCount = (prev?.KillCount ?? 0) + 1,
            LastAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
        });
        while (flags.Enemies.Count > 20) flags.Enemies.RemoveAt(flags.Enemies.Count - 1);
        PlayerFlagsHelper.Save(victim, flags);
    }

    public static (long StoneLoot, string DropLine) ApplyKillLoot(
        PlayerEntity attacker, PlayerEntity victim, bool victimWasRedName)
    {
        var dropPct = victim.RedName switch
        {
            >= 500 => 0.20,
            >= 100 => 0.10,
            > 0 => 0.01,
            _ => 0.01
        };
        var loot = Math.Max(50, (long)(victim.SpiritStones * dropPct));
        victim.SpiritStones = Math.Max(0, victim.SpiritStones - loot);
        attacker.SpiritStones += loot;
        var lines = new List<string> { $"🧼灵石+{loot}" };

        if (!victimWasRedName && victim.RedName < 500 && Random.Shared.NextDouble() < 0.12)
        {
            var data = EquipmentStateHelper.Load(victim);
            var droppable = data.Bag.Where(e => !e.Locked).ToList();
            if (droppable.Count > 0)
            {
                var item = droppable[Random.Shared.Next(droppable.Count)];
                data.Bag.Remove(item);
                EquipmentStateHelper.Save(victim, data);
                var atkData = EquipmentStateHelper.Load(attacker);
                if (atkData.Bag.Count < 80)
                {
                    item.Id = atkData.NextBagId++;
                    atkData.Bag.Add(item);
                    EquipmentStateHelper.Save(attacker, atkData);
                    lines.Add($"⚔缴获装备【{item.Name}】");
                }
            }
        }

        RecordEnemy(victim, attacker);
        return (loot, string.Join("\n", lines));
    }
}
