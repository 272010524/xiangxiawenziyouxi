using Xiuxian.Game.Content;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Domain;

/// <summary>
/// 领域 vs 套装战斗优先级（客户：领域触发效果 &gt; 套装触发效果）。
/// 属性向套装加成仍走 <see cref="Equipment.ArtifactSetBonusCalculator"/>；
/// 套装战斗被动（如暴君致盲、魅影反伤）在领域展开时被抑制。
/// </summary>
internal static class CombatPriorityArbiter
{
    public static bool AllowEquipmentSetCombatPassive(PlayerEntity p, GameConfigStore config) =>
        DomainCombatResolver.EquipmentSetCombatPassiveAllowed(p, config);

    public static string SuppressionHint(PlayerEntity p, GameConfigStore config)
    {
        if (!AllowEquipmentSetCombatPassive(p, config))
            return "（领域优先：套装战斗效果未生效）";
        return "";
    }
}
