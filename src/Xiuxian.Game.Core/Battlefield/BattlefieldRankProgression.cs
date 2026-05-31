using Xiuxian.Game.Content.Models;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Battlefield;

public static class BattlefieldRankProgression
{
    public static int ComputeWinBaseMerit(int rankId, BattlefieldCombatRulesConfig combat) =>
        rankId >= combat.WinMeritMinRankIdForHigh ? combat.WinMeritHigh : combat.WinMeritLow;

    public static int ApplyStarDelta(
        PlayerEntity p,
        IReadOnlyList<BattlefieldRankDef> ranks,
        int delta,
        int maxGain)
    {
        if (delta == 0) return 0;
        var rank = ranks.FirstOrDefault(r => r.Id == p.BattlefieldRankId);
        if (rank?.StarsFrozen == true) return 0;

        var applied = 0;
        if (delta > 0)
        {
            for (var i = 0; i < delta && applied < maxGain; i++)
            {
                if (!AddOneStar(p, ranks)) break;
                applied++;
            }
        }
        else
        {
            for (var i = 0; i < -delta; i++)
            {
                if (!RemoveOneStar(p, ranks)) break;
                applied--;
            }
        }
        return applied;
    }

    public static bool CanLoseStars(PlayerEntity p, BattlefieldRankDef? rank) =>
        rank is not null && !rank.IsProtectionTier && !rank.StarsFrozen;

    private static bool AddOneStar(PlayerEntity p, IReadOnlyList<BattlefieldRankDef> ranks)
    {
        var rank = ranks.FirstOrDefault(r => r.Id == p.BattlefieldRankId);
        if (rank is null || rank.StarsFrozen) return false;
        if (!rank.UseStage)
        {
            p.BattlefieldStars++;
            if (p.BattlefieldRankId < ranks.Max(r => r.Id))
            {
                p.BattlefieldRankId++;
                p.BattlefieldStage = 1;
                p.BattlefieldStars = 1;
            }
            return true;
        }

        p.BattlefieldStars++;
        var maxStars = rank.StarsPerStage;
        if (p.BattlefieldStars > maxStars)
        {
            p.BattlefieldStars = 1;
            p.BattlefieldStage++;
            if (p.BattlefieldStage > rank.MaxStage)
            {
                p.BattlefieldStage = 1;
                var next = ranks.FirstOrDefault(r => r.Id == p.BattlefieldRankId + 1);
                if (next is null) { p.BattlefieldStage = rank.MaxStage; p.BattlefieldStars = maxStars; return false; }
                p.BattlefieldRankId = next.Id;
            }
        }
        return true;
    }

    private static bool RemoveOneStar(PlayerEntity p, IReadOnlyList<BattlefieldRankDef> ranks)
    {
        var rank = ranks.FirstOrDefault(r => r.Id == p.BattlefieldRankId);
        if (rank is null || rank.IsProtectionTier || rank.StarsFrozen) return false;

        if (!rank.UseStage)
        {
            if (p.BattlefieldRankId == 1 && p.BattlefieldStars <= 1) return false;
            p.BattlefieldStars--;
            if (p.BattlefieldStars < 1)
            {
                if (p.BattlefieldRankId <= 1) { p.BattlefieldStars = 1; return false; }
                p.BattlefieldRankId--;
                var prev = ranks.First(r => r.Id == p.BattlefieldRankId);
                p.BattlefieldStars = prev.StarsPerStage;
            }
            return true;
        }

        if (p.BattlefieldStage == 1 && p.BattlefieldStars == 0)
        {
            DemoteToPreviousRankMax(p, ranks);
            return true;
        }

        p.BattlefieldStars--;
        if (p.BattlefieldStars >= 1) return true;

        if (p.BattlefieldStage > 1)
        {
            p.BattlefieldStage--;
            p.BattlefieldStars = rank.StarsPerStage;
            return true;
        }

        DemoteToPreviousRankMax(p, ranks);
        return true;
    }

    private static void DemoteToPreviousRankMax(PlayerEntity p, IReadOnlyList<BattlefieldRankDef> ranks)
    {
        if (p.BattlefieldRankId <= 1)
        {
            p.BattlefieldStars = Math.Max(1, p.BattlefieldStars);
            return;
        }
        var prev = ranks.FirstOrDefault(r => r.Id == p.BattlefieldRankId - 1);
        if (prev is null) return;
        p.BattlefieldRankId = prev.Id;
        if (prev.UseStage)
        {
            p.BattlefieldStage = prev.MaxStage;
            p.BattlefieldStars = Math.Min(4, prev.StarsPerStage);
        }
        else
        {
            p.BattlefieldStage = 1;
            p.BattlefieldStars = Math.Max(1, prev.StarsPerStage);
        }
    }
}
