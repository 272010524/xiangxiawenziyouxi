using System.Text.Json;

namespace Xiuxian.Tools.Doctor;

internal static class SpiritualRootConfigValidation
{
    private static readonly HashSet<string> BaseRootIds =
        new(StringComparer.OrdinalIgnoreCase) { "metal", "wood", "water", "fire", "earth" };

    private static readonly HashSet<string> VariantRootIds =
        new(StringComparer.OrdinalIgnoreCase) { "thunder", "wind", "ice", "yang", "dark" };

    public static void Validate(JsonElement root, string file, DoctorReport report)
    {
        var name = Path.GetFileName(file);
        if (!string.Equals(root.GetProperty("status").GetString(), "active", StringComparison.OrdinalIgnoreCase))
            return;

        switch (name.ToLowerInvariant())
        {
            case "spiritual_roots.json":
                ValidateRoots(root, file, report);
                break;
            case "spiritual_root_skills.json":
                ValidateSkills(root, file, report);
                break;
            case "spiritual_root_restraints.json":
                ValidateRestraints(root, file, report);
                break;
            case "spiritual_skill_progression.json":
                ValidateProgression(root, file, report);
                break;
            case "spiritual_skill_costs.json":
                ValidateCosts(root, file, report);
                break;
        }
    }

    private static void ValidateRoots(JsonElement root, string file, DoctorReport report)
    {
        var roots = root.GetProperty("roots").EnumerateArray().ToList();
        if (roots.Count != 10)
            report.AddError("spiritual-root", file, "roots must contain exactly 10 entries (5 base + 5 variant)");
        var baseCount = roots.Count(r => string.Equals(r.GetProperty("type").GetString(), "base", StringComparison.OrdinalIgnoreCase));
        var variantCount = roots.Count(r => string.Equals(r.GetProperty("type").GetString(), "variant", StringComparison.OrdinalIgnoreCase));
        if (baseCount != 5) report.AddError("spiritual-root", file, "must have 5 base roots");
        if (variantCount != 5) report.AddError("spiritual-root", file, "must have 5 variant roots");
        var ids = roots.Select(r => r.GetProperty("rootId").GetString() ?? "").ToList();
        if (ids.Distinct(StringComparer.OrdinalIgnoreCase).Count() != ids.Count)
            report.AddError("spiritual-root", file, "rootId must be unique");
        if (root.GetProperty("rules").GetProperty("variantSelectLevel").GetInt32() != 91)
            report.AddError("spiritual-root", file, "rules.variantSelectLevel must be 91");
    }

    private static void ValidateSkills(JsonElement root, string file, DoctorReport report)
    {
        var skills = root.GetProperty("skills").EnumerateArray().ToList();
        if (skills.Count != 15)
            report.AddError("spiritual-root-skills", file, "skills must contain 15 entries");
        var keys = skills.Select(s => s.GetProperty("skillKey").GetString() ?? "").ToList();
        if (keys.Distinct(StringComparer.OrdinalIgnoreCase).Count() != keys.Count)
            report.AddError("spiritual-root-skills", file, "skillKey must be unique");
        foreach (var s in skills)
        {
            var rootId = s.GetProperty("rootId").GetString() ?? "";
            if (!BaseRootIds.Contains(rootId) && !VariantRootIds.Contains(rootId))
                report.AddError("spiritual-root-skills", file, $"unknown rootId: {rootId}");
            var unlock = s.GetProperty("unlockLevel").GetInt32();
            if (BaseRootIds.Contains(rootId) && unlock != 1)
                report.AddError("spiritual-root-skills", file, $"base skill {s.GetProperty("skillKey").GetString()} unlockLevel must be 1");
            if (VariantRootIds.Contains(rootId) && unlock is not (91 or 121))
                report.AddError("spiritual-root-skills", file, $"variant skill unlockLevel must be 91 or 121");
        }
    }

    private static void ValidateRestraints(JsonElement root, string file, DoctorReport report)
    {
        var fe = root.GetProperty("fiveElement");
        if (fe.GetProperty("percent").GetInt32() != 30)
            report.AddError("spiritual-root-restraints", file, "fiveElement.percent must be 30");
        if (fe.GetProperty("chain").GetArrayLength() != 5)
            report.AddError("spiritual-root-restraints", file, "fiveElement.chain must have 5 entries");
        var va = root.GetProperty("variant");
        if (va.GetProperty("percent").GetInt32() != 10)
            report.AddError("spiritual-root-restraints", file, "variant.percent must be 10");
        if (va.GetProperty("chain").GetArrayLength() != 5)
            report.AddError("spiritual-root-restraints", file, "variant.chain must have 5 entries");
    }

    private static void ValidateProgression(JsonElement root, string file, DoctorReport report)
    {
        var prof = root.GetProperty("proficiency");
        if (prof.GetProperty("maxLevel").GetInt32() != 10)
            report.AddError("spiritual-skill-progression", file, "proficiency.maxLevel must be 10");
        if (prof.GetProperty("maxBonusPercent").GetInt32() != 10)
            report.AddError("spiritual-skill-progression", file, "proficiency.maxBonusPercent must be 10");
        var exp = prof.GetProperty("expByLevel").EnumerateArray().Select(e => e.GetInt32()).ToList();
        if (exp.Count != 10)
            report.AddError("spiritual-skill-progression", file, "expByLevel must have 10 entries");
        for (var i = 0; i < exp.Count; i++)
        {
            var expected = (i + 1) * 20000;
            if (exp[i] != expected)
                report.AddError("spiritual-skill-progression", file, $"expByLevel[{i}] must be {expected}");
        }
        var apt = root.GetProperty("aptitude");
        if (apt.GetProperty("maxPoints").GetInt32() != 100)
            report.AddError("spiritual-skill-progression", file, "aptitude.maxPoints must be 100");
    }

    private static void ValidateCosts(JsonElement root, string file, DoctorReport report)
    {
        var cost = root.GetProperty("spiritPowerCost");
        if (cost.GetProperty("elementBaseSkill").GetInt32() != 500)
            report.AddError("spiritual-skill-costs", file, "elementBaseSkill must be 500");
        if (cost.GetProperty("variantPrimarySkill").GetInt32() != 800)
            report.AddError("spiritual-skill-costs", file, "variantPrimarySkill must be 800");
        if (cost.GetProperty("divineLowTier").GetInt32() != 1200)
            report.AddError("spiritual-skill-costs", file, "divineLowTier must be 1200");
        if (cost.GetProperty("divineMidTier").GetInt32() != 1500)
            report.AddError("spiritual-skill-costs", file, "divineMidTier must be 1500");
        if (cost.GetProperty("divineHighTier").GetInt32() != 2000)
            report.AddError("spiritual-skill-costs", file, "divineHighTier must be 2000");
        var tpl = root.GetProperty("domainSoulRules").GetProperty("insufficientSpiritPower")
            .GetProperty("messageTemplate").GetString() ?? "";
        if (!tpl.Contains("{skillName}"))
            report.AddError("spiritual-skill-costs", file, "insufficientSpiritPower.messageTemplate must contain {skillName}");
    }
}
