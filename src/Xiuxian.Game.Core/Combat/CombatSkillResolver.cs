using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Specialization;
using Xiuxian.Game.Core.SpiritRoot;
using Xiuxian.Game.Core.SpiritualRoot;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Combat;

public static class CombatSkillResolver
{
    public static CombatSkillHit? Resolve(PlayerEntity player, string cmd, GameConfigStore config)
    {
        var spiritual = SpiritualCombatSkillResolver.TryResolve(player, cmd, config);
        if (spiritual is not null) return spiritual;

        var rootSt = SpiritRootStateHelper.Load(player);
        if (rootSt.WuxingElement is not null)
        {
            foreach (var sk in config.SpiritRoots.WuxingSkills.Where(s => s.Element == rootSt.WuxingElement))
            {
                if (rootSt.WuxingSkillLevels.GetValueOrDefault(sk.Key) <= 0) continue;
                if (sk.Name.Equals(cmd, StringComparison.OrdinalIgnoreCase) ||
                    sk.Key.Equals(cmd, StringComparison.OrdinalIgnoreCase))
                    return new CombatSkillHit(sk.Key, sk.Name, 1.1);
            }
        }

        if (rootSt.VariantKey is not null)
        {
            var v = config.SpiritRoots.Variants.FirstOrDefault(x => x.Key == rootSt.VariantKey);
            if (v is not null && (v.SkillName.Equals(cmd, StringComparison.OrdinalIgnoreCase) ||
                                  v.SkillKey.Equals(cmd, StringComparison.OrdinalIgnoreCase)))
                return new CombatSkillHit(v.SkillKey, v.SkillName, 1.2 + rootSt.VariantSkillLevel * 0.05);
        }

        var levels = SkillStateHelper.LoadLevels(player);
        if (!string.IsNullOrEmpty(player.SpecializationKey))
        {
            foreach (var sk in config.Specialization.Skills.Where(s => s.Spec == player.SpecializationKey))
            {
                if (levels.GetValueOrDefault(sk.Key) <= 0) continue;
                if (sk.Name.Equals(cmd, StringComparison.OrdinalIgnoreCase) ||
                    sk.Key.Equals(cmd, StringComparison.OrdinalIgnoreCase))
                    return new CombatSkillHit(sk.Key, sk.Name, 1.2 + levels[sk.Key] * 0.05);
            }
        }

        return null;
    }
}
