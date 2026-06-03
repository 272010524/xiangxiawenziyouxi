using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Core.Equipment;
using Xiuxian.Game.Core.RunRing;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class RunRingEquipmentTaskPhase28BTests
{
    [Fact]
    public async Task SubmitEquipment_Rejects_Worn_Item()
    {
        var (svc, db) = RunRing28BTestHost.Create();
        var equip = new ZhengfaEquipmentData
        {
            NextBagId = 2,
            Bag =
            [
                new EquipEntry { Id = 1, Slot = "weapon", Name = "剑", Grade = "A", RealmBand = "91" }
            ],
            Equipped = new Dictionary<string, int> { ["weapon"] = 1 }
        };
        var state = new RunRingStateHelper.RunRingState
        {
            WeekKey = RunRing28BTestHost.CurrentWeekKey(),
            TaskType = RunRingTaskTypes.SubmitEquipmentByRealm,
            RequiredEquipSlot = "weapon",
            RequiredEquipRealmKey = "91",
            CurrentTaskDesc = "装备",
            ClientName = "c",
            SubmitHint = "提交装备"
        };
        var wx = RunRing28BTestHost.SeedPlayer(db, svc, 95, runRingJson: JsonSerializer.Serialize(state), equipment: equip);
        var (ok, reply) = await svc.SubmitEquipmentForRunRingAsync(wx, 1);
        Assert.False(ok);
        Assert.Contains("已穿戴", reply);
        var p = await db.Players.FirstAsync(x => x.WxId == wx);
        var data = EquipmentStateHelper.Load(p);
        Assert.Single(data.Bag);
    }

    [Fact]
    public async Task SubmitEquipment_Accepts_SameRealm_SameSlot()
    {
        var (svc, db) = RunRing28BTestHost.Create();
        var equip = new ZhengfaEquipmentData
        {
            NextBagId = 2,
            Bag =
            [
                new EquipEntry { Id = 1, Slot = "weapon", Name = "任意剑", Grade = "B", RealmBand = "91" }
            ]
        };
        var state = new RunRingStateHelper.RunRingState
        {
            WeekKey = RunRing28BTestHost.CurrentWeekKey(),
            TaskType = RunRingTaskTypes.SubmitEquipmentByRealm,
            RequiredEquipSlot = "weapon",
            RequiredEquipRealmKey = "91",
            CurrentTaskDesc = "装备",
            ClientName = "c",
            SubmitHint = "提交装备"
        };
        var wx = RunRing28BTestHost.SeedPlayer(db, svc, 95, runRingJson: JsonSerializer.Serialize(state), equipment: equip);
        var (ok, _) = await svc.SubmitEquipmentForRunRingAsync(wx, 1);
        Assert.True(ok);
        var p = await db.Players.FirstAsync(x => x.WxId == wx);
        Assert.Empty(EquipmentStateHelper.Load(p).Bag);
    }
}
