using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Kunlun.Trial;

public sealed record KunlunTrialStarResult(
    int StarDelta,
    int RankDelta,
    bool ReachedTrueDisciple,
    bool GrantedTrueDiscipleReward,
    string RankName);

public static class KunlunTrialRankProgression
{
    public static bool IsStarsFrozen(KunlunTrialAuxState aux, KunlunTrialRulesConfigFile rules) =>
        rules.MaxRankReward.FreezeStarsAfterClaimed
        && aux.MaxRankRewardClaimed
        && aux.TrialRankId >= rules.MaxRankReward.RankId;

    public static KunlunTrialStarResult ApplyBattleOutcome(
        KunlunTrialAuxState aux,
        bool won,
        KunlunTrialRanksConfigFile ranks,
        KunlunTrialRulesConfigFile rules)
    {
        var rankName = ranks.Ranks.FirstOrDefault(r => r.Id == aux.TrialRankId)?.Name ?? $"段位{aux.TrialRankId}";
        if (IsStarsFrozen(aux, rules))
            return new KunlunTrialStarResult(0, 0, false, false, rankName);

        var beforeRank = aux.TrialRankId;
        var starDelta = 0;
        var rankDelta = 0;
        if (won)
        {
            var def = ranks.Ranks.FirstOrDefault(r => r.Id == aux.TrialRankId);
            if (def is null) return new KunlunTrialStarResult(0, 0, false, false, rankName);
            aux.TrialStars++;
            starDelta = 1;
            if (aux.TrialStars >= def.StarsPerStage && aux.TrialRankId < ranks.Ranks.Max(r => r.Id))
            {
                aux.TrialRankId++;
                aux.TrialStars = 0;
                rankDelta = 1;
                rankName = ranks.Ranks.First(r => r.Id == aux.TrialRankId).Name;
            }
        }
        else if (aux.TrialStars > 0)
        {
            aux.TrialStars--;
            starDelta = -1;
        }

        var reachedTrue = aux.TrialRankId >= rules.MaxRankReward.RankId && beforeRank < rules.MaxRankReward.RankId;
        var granted = false;
        if (aux.TrialRankId >= rules.MaxRankReward.RankId && !aux.MaxRankRewardClaimed && rules.MaxRankReward.OncePerLife)
            granted = true;

        return new KunlunTrialStarResult(starDelta, rankDelta, reachedTrue || aux.TrialRankId >= rules.MaxRankReward.RankId, granted, rankName);
    }

    public static string GrantTrueDiscipleReward(PlayerEntity p, KunlunTrialAuxState aux, KunlunTrialRulesConfigFile rules)
    {
        if (aux.MaxRankRewardClaimed) return "";
        foreach (var item in rules.MaxRankReward.Items)
        {
            if (string.IsNullOrWhiteSpace(item.ItemKey) || item.Count <= 0) continue;
            var inv = InventoryHelper.Parse(p.InventoryJson);
            InventoryHelper.Add(inv, item.ItemKey, item.Count);
            p.InventoryJson = InventoryHelper.Serialize(inv);
        }
        aux.MaxRankRewardClaimed = true;
        var rewardLine = rules.MaxRankReward.Items.Count > 0
            ? string.Join("、", rules.MaxRankReward.Items.Select(i => $"{i.ItemKey}×{i.Count}"))
            : "仙气×5";
        return $"🎁一次性奖励：{rewardLine}（真传弟子终生仅一次）";
    }

    public static void ApplyAfkBan(KunlunTrialAuxState aux, KunlunTrialRulesConfigFile rules, DateTimeOffset now)
    {
        aux.TrialAfkCount++;
        var days = aux.TrialAfkCount >= 2 ? rules.Afk.BanDaysSecond : rules.Afk.BanDaysFirst;
        aux.BannedUntil = now.AddDays(days);
    }
}
