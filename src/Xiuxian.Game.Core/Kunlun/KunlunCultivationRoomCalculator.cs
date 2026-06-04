using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Cave;
using Xiuxian.Game.Core.DaoFruit;
using Xiuxian.Game.Core.HeartMethods;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Kunlun;

public sealed record KunlunCultivationSettlement(
    int BillableHours,
    long Cultivation,
    long Insight,
    int SkillProficiencyTotal,
    double CultMul,
    double InsightMul,
    int EffectiveCaveLevel);

public static class KunlunCultivationRoomCalculator
{
    public static (int CaveLevel, int ArrayLevel) ResolveEffectiveCaveLevels(
        PlayerEntity p, PlayerEntity? partner, KunlunCultivationRoomConfigFile rules)
    {
        if (partner is null || !rules.DualUsesHigherCaveBonuses)
            return (p.CaveLevel, p.SpiritArrayLevel);
        return (Math.Max(p.CaveLevel, partner.CaveLevel), Math.Max(p.SpiritArrayLevel, partner.SpiritArrayLevel));
    }

    public static KunlunCultivationSettlement Settle(
        PlayerEntity p,
        PlayerEntity? partner,
        KunlunCultivationRoomState room,
        KunlunCultivationRoomConfigFile rules,
        GameConfigStore config,
        TimeSpan elapsed,
        int veinBonusPct,
        double charmMul)
    {
        var planned = Math.Max(rules.MinBillableHours, room.PlannedHours);
        var maxSession = room.UsedDelayToken
            ? config.ExpLevels.MaxAfkHoursWithDelayToken
            : config.ExpLevels.MaxAfkHours;
        maxSession = Math.Min(rules.MaxHoursPerSession, maxSession);
        var elapsedHours = Math.Min(planned, Math.Min(maxSession, elapsed.TotalHours));
        var billable = Math.Max(rules.MinBillableHours, (int)Math.Floor(elapsedHours));
        if (elapsed.TotalMinutes >= 1 && billable < rules.MinBillableHours)
            billable = rules.MinBillableHours;

        var (caveLv, arrayLv) = ResolveEffectiveCaveLevels(p, partner, rules);
        var (cultMul, insightMul) = rules.InheritsCaveBonuses
            ? CaveBonusHelper.GetDazuoMultipliers(caveLv, arrayLv, config, veinBonusPct)
            : (1.0, 1.0);
        cultMul *= Math.Max(0.01, rules.RoomCultivationMultiplier);
        if (partner is not null && room.DualActive)
            cultMul *= Math.Max(0.01, rules.DualCultivationMultiplier);

        var heart = HeartMethodStateHelper.SumBonuses(p, config);
        var baseCult = rules.BaseCultivationPerHour;
        var cult = (long)(baseCult * billable * cultMul * charmMul * (1 + heart.AfkCultMul));
        cult = DaoFruitRewardHelper.ApplyCultivationMultiplier(p, cult);

        var baseInsight = config.ExpLevels.AfkBasePerHour.Insight * Math.Max(1, p.Level);
        var insight = rules.InheritsCaveBonuses
            ? (long)(baseInsight * billable * insightMul * (1 + heart.AfkCultMul))
            : 0;

        var skillProf = rules.InheritsCaveBonuses
            ? caveLv * rules.SkillProficiencyPerCaveLevelPerHour * billable
            : 0;

        return new KunlunCultivationSettlement(billable, cult, insight, skillProf, cultMul, insightMul, caveLv);
    }

    public static void ApplySkillProficiency(PlayerEntity p, int totalExp)
    {
        if (totalExp <= 0) return;
        var flags = PlayerFlagsHelper.Load(p);
        var st = flags.SpiritualRoot;
        if (st is null || st.LearnedSkills.Count == 0) return;
        var per = Math.Max(1, totalExp / st.LearnedSkills.Count);
        foreach (var key in st.LearnedSkills)
            st.SkillExp[key] = st.SkillExp.GetValueOrDefault(key) + per;
        PlayerFlagsHelper.Save(p, flags);
    }
}
