using System.Text.Json;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.RunRing;

public static class RunRingStateHelper
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public static RunRingState Load(PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.RunRingJson)) return new RunRingState { SkipsRemaining = 1 };
        try { return JsonSerializer.Deserialize<RunRingState>(p.RunRingJson, JsonOpts) ?? new(); }
        catch { return new RunRingState { SkipsRemaining = 1 }; }
    }

    public static void Save(PlayerEntity p, RunRingState s) =>
        p.RunRingJson = JsonSerializer.Serialize(s, JsonOpts);

    public sealed class RunRingState
    {
        public string WeekKey { get; set; } = "";
        public int RunIndex { get; set; }
        public int CurrentRing { get; set; } = 1;
        public int SkipsRemaining { get; set; } = 1;
        public string TaskType { get; set; } = "";
        public string? ItemKey { get; set; }
        public int NeedCount { get; set; }
        public int NeedMinutes { get; set; }
        public int LilianProgress { get; set; }
        public bool ExploreDone { get; set; }
        public int AlchemyDone { get; set; }
        public int ForgeDone { get; set; }
        public int DungeonDone { get; set; }
        public string ClientName { get; set; } = "";
        public string CurrentTaskDesc { get; set; } = "";
        public string SubmitHint { get; set; } = "";
        public int TaofaMapId { get; set; }
        public bool TaofaDone { get; set; }
        public int RefineDone { get; set; }
        public string LifeSkillKey { get; set; } = "";
        public int LifeSkillTargetLevel { get; set; }
        public string MinEquipGrade { get; set; } = "C";
        public bool EquipSubmitted { get; set; }
        public bool WeeklyResetUsed { get; set; }
        public List<RunRingMilestoneClaim> MilestoneClaims { get; set; } = [];
        public List<string> RingPlan { get; set; } = [];
        public int PlanRunIndex { get; set; } = -1;
        public int ForcedLowerRealmRing { get; set; } = -1;
        public string RequiredEquipRealmKey { get; set; } = "";
        public string RequiredEquipSlot { get; set; } = "";
        public bool DisturbDone { get; set; }
        public long ExploreBaselineExploresToday { get; set; }
        public long LastDisturbAtUnix { get; set; }
    }

    public sealed class RunRingMilestoneClaim
    {
        public int RunIndex { get; set; }
        public int Ring { get; set; }
    }
}
