using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Battlefield;

public sealed class BattlefieldAiPlayerFactory(GameConfigStore config)
{
    public BattlefieldParticipantSnapshot Create(
        int slot,
        long anchorPower,
        int rankId,
        int winStreak,
        int loseStreak,
        bool isCaptain)
    {
        var rules = config.BattlefieldRules.Ai;
        var scale = ResolveScale(rankId, winStreak, loseStreak, rules);
        var variance = rules.PowerVariancePercent / 100.0;
        var factor = scale * (1.0 + (Random.Shared.NextDouble() * 2 - 1) * variance);
        var power = Math.Max(1000, (long)(anchorPower * factor));
        var hp = power * 8;
        return new BattlefieldParticipantSnapshot
        {
            Slot = slot,
            WxId = null,
            DisplayName = $"AI·{config.BattlefieldRanks.Ranks.FirstOrDefault(r => r.Id == rankId)?.Name ?? "战士"}",
            IsCaptain = isCaptain,
            IsAi = true,
            RealmName = "AI",
            CombatPower = power,
            Hp = hp,
            Spirit = power,
            Soul = power / 2,
            Domain = "—",
            BattlefieldRankId = rankId
        };
    }

    private static double ResolveScale(int rankId, int winStreak, int loseStreak, BattlefieldAiRulesConfig rules)
    {
        var key = rankId.ToString();
        var baseScale = rules.RankDifficultyScale.TryGetValue(key, out var s) ? s : 1.0;
        if (winStreak >= rules.WinStreakHarderAt) baseScale += 0.05;
        if (loseStreak >= rules.LoseStreakEasierAt) baseScale -= 0.05;
        return Math.Clamp(baseScale, 0.5, 2.0);
    }
}
