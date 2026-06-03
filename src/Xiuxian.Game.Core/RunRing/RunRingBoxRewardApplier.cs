using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.RunRing;

public static class RunRingBoxRewardApplier
{
    public static string ApplyItem(PlayerEntity p, string itemKey, int count, GameConfigStore config)
    {
        var inv = InventoryHelper.Parse(p.InventoryJson);
        InventoryHelper.Add(inv, itemKey, count);
        InventoryHelper.Save(p, inv);
        return $"{config.GetItemName(itemKey)}×{count}";
    }

    public static string ApplySpiritualSkillExp(PlayerEntity p, int amount, GameConfigStore config)
    {
        var flags = PlayerFlagsHelper.Load(p);
        var st = flags.SpiritualRoot;
        if (st is null || st.LearnedSkills.Count == 0)
        {
            const string fallback = "xinfa_canjuan";
            return ApplyItem(p, fallback, 1, config) + "（无已学灵根技能，改发心法残卷×1）";
        }
        var keys = st.LearnedSkills.ToList();
        var pick = keys[Random.Shared.Next(keys.Count)];
        st.SkillExp[pick] = st.SkillExp.GetValueOrDefault(pick) + amount;
        PlayerFlagsHelper.Save(p, flags);
        var name = config.SpiritualRootSkills.Skills
            .FirstOrDefault(s => string.Equals(s.SkillKey, pick, StringComparison.OrdinalIgnoreCase))
            ?.DisplayName ?? pick;
        return $"【{name}】熟练度经验+{amount}";
    }

    public static string ApplyLifeSkillExp(PlayerEntity p, string skillKey, int amount, GameConfigStore config) =>
        skillKey switch
        {
            "herb" => BumpLife(p, "采药", amount, config, LifeField.Herb),
            "mine" => BumpLife(p, "挖矿", amount, config, LifeField.Mine),
            "forge" => BumpLife(p, "锻造", amount, config, LifeField.Forge),
            "alchemy" => BumpLife(p, "炼丹", amount, config, LifeField.Alchemy),
            "fishing" => BumpFishing(p, amount, config),
            _ => $"❌生活技能【{skillKey}】暂未支持"
        };

    private enum LifeField { Herb, Mine, Forge, Alchemy }

    private static string BumpLife(PlayerEntity p, string label, int amount, GameConfigStore config, LifeField field)
    {
        var (level, exp) = field switch
        {
            LifeField.Herb => (p.HerbLevel, p.HerbExp),
            LifeField.Mine => (p.MineLevel, p.MineExp),
            LifeField.Forge => (p.ForgeLevel, p.ForgeExp),
            LifeField.Alchemy => (p.AlchemyLevel, p.AlchemyExp),
            _ => (1, 0)
        };
        var newExp = AddExp(level, exp, amount, config, out var newLevel);
        switch (field)
        {
            case LifeField.Herb: p.HerbLevel = newLevel; p.HerbExp = newExp; break;
            case LifeField.Mine: p.MineLevel = newLevel; p.MineExp = newExp; break;
            case LifeField.Forge: p.ForgeLevel = newLevel; p.ForgeExp = newExp; break;
            case LifeField.Alchemy: p.AlchemyLevel = newLevel; p.AlchemyExp = newExp; break;
        }
        return $"{label}经验+{amount}";
    }

    private static string BumpFishing(PlayerEntity p, int amount, GameConfigStore config)
    {
        var flags = PlayerFlagsHelper.Load(p);
        var newExp = AddExp(flags.FishingLevel, flags.FishingExp, amount, config, out var newLevel);
        flags.FishingLevel = newLevel;
        flags.FishingExp = newExp;
        PlayerFlagsHelper.Save(p, flags);
        return $"钓鱼经验+{amount}";
    }

    private static int AddExp(int level, int current, int add, GameConfigStore config, out int newLevel)
    {
        var maxLevel = Math.Max(1, config.LifeSkills.MaxSkillLevel);
        newLevel = Math.Clamp(level, 1, maxLevel);
        if (newLevel >= maxLevel) return 0;
        current += add;
        while (newLevel < maxLevel && current >= ExpNeed(newLevel, config))
        {
            current -= ExpNeed(newLevel, config);
            newLevel++;
        }
        return newLevel >= maxLevel ? 0 : current;
    }

    private static int ExpNeed(int level, GameConfigStore config)
    {
        var life = config.LifeSkills;
        var maxLevel = Math.Max(1, life.MaxSkillLevel);
        if (level >= maxLevel) return life.SkillExpAfterMax;
        if (level <= 1) return life.SkillExpLevel1;
        if (level >= 99) return life.SkillExpLevel99;
        var decade = (level - 1) / 10;
        var baseNeed = life.SkillExpLevel1 + decade * decade * 45 + level * (decade + 8);
        return Math.Min(life.SkillExpLevel99, Math.Max(life.SkillExpLevel1, baseNeed));
    }
}
