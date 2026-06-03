using Xiuxian.Game.Content.Models;

namespace Xiuxian.Game.Core.Conquest;

public static class ConquestTokenLevelingHelper
{
    public static bool IsActive(ConquestTokenLevelingConfigFile? cfg) =>
        cfg is not null
        && string.Equals(cfg.Status, "active", StringComparison.OrdinalIgnoreCase)
        && cfg.Segments.Count > 0;

    public static int UsesPerLevel(int playerLevel, ConquestTokenLevelingConfigFile cfg)
    {
        var level = Math.Max(1, playerLevel);
        foreach (var seg in cfg.Segments)
        {
            if (level >= seg.MinPlayerLevel && level <= seg.MaxPlayerLevel)
                return Math.Max(1, seg.UsesPerLevel);
        }
        var last = cfg.Segments[^1];
        return Math.Max(1, last.UsesPerLevel);
    }

    /// <summary>
    /// 累计征伐行动次数（开启/扫荡/雇佣等），按玩家等级段阈值升级征伐令等级。
    /// </summary>
    public static ConquestTokenLevelingResult ApplyActionUses(
        ConquestTokenState state,
        int playerLevel,
        int actionCount,
        ConquestTokenLevelingConfigFile cfg)
    {
        if (actionCount < 1) return ConquestTokenLevelingResult.None;
        var gained = 0;
        for (var i = 0; i < actionCount; i++)
        {
            state.UsesTowardNextLevel++;
            var need = UsesPerLevel(playerLevel, cfg);
            while (state.UsesTowardNextLevel >= need)
            {
                state.UsesTowardNextLevel -= need;
                state.TokenLevel++;
                gained++;
                need = UsesPerLevel(playerLevel, cfg);
            }
        }
        return gained > 0
            ? new ConquestTokenLevelingResult(gained, state.TokenLevel, $"🎉征伐令升至 Lv{state.TokenLevel}\n")
            : ConquestTokenLevelingResult.None;
    }

    public static string FormatProgress(
        ConquestTokenState state,
        int playerLevel,
        ConquestTokenLevelingConfigFile cfg)
    {
        var need = UsesPerLevel(playerLevel, cfg);
        return $"📊征伐令等级：Lv{Math.Max(1, state.TokenLevel)}（{state.UsesTowardNextLevel}/{need}）\n";
    }
}

public readonly record struct ConquestTokenLevelingResult(int LevelsGained, int TokenLevel, string LevelUpLine)
{
    public static ConquestTokenLevelingResult None => new(0, 0, "");
}