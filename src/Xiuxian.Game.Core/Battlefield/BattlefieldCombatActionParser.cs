namespace Xiuxian.Game.Core.Battlefield;

public static class BattlefieldCombatActionParser
{
    public static bool TryParse(string input, out BattlefieldCombatAction action)
    {
        action = null!;
        var t = input.Trim();
        if (t.Length == 0) return false;
        if (t.StartsWith("攻击", StringComparison.Ordinal)) return false;

        if (TryParseAtRobotBasic(ref t, out action))
            return true;

        if (TryStripLegacyPrefixes(ref t))
        {
            if (t.StartsWith("攻击", StringComparison.Ordinal)) return false;
        }

        if (TryParseNumberSuffix(t, out var baseCmd, out var slot))
        {
            if (IsBasicToken(baseCmd))
            {
                action = new BattlefieldCombatAction { IsBasicAttack = true, TargetSlot = slot };
                return true;
            }
            action = new BattlefieldCombatAction { SkillCommand = baseCmd, TargetSlot = slot };
            return true;
        }

        if (IsBasicToken(t))
        {
            action = new BattlefieldCombatAction { IsBasicAttack = true };
            return true;
        }

        if (t.Length is > 0 and <= 24 && !t.StartsWith('【'))
        {
            action = new BattlefieldCombatAction { SkillCommand = t };
            return true;
        }

        return false;
    }

    private static bool TryStripLegacyPrefixes(ref string t)
    {
        if (t.StartsWith("boss#", StringComparison.OrdinalIgnoreCase))
        {
            t = t["boss#".Length..].Trim();
            return true;
        }
        if (t.StartsWith('@'))
        {
            var body = t[1..].Trim();
            var sp = body.IndexOf(' ');
            t = sp > 0 ? body[(sp + 1)..].Trim() : body;
            return true;
        }
        return false;
    }

    private static bool TryParseNumberSuffix(string t, out string baseCmd, out int? slot)
    {
        baseCmd = t;
        slot = null;
        var hash = t.LastIndexOf('#');
        if (hash <= 0 || hash >= t.Length - 1) return false;
        if (!int.TryParse(t[(hash + 1)..], out var n) || n < 1) return false;
        baseCmd = t[..hash].Trim();
        slot = n;
        return true;
    }

    private static bool IsBasicToken(string t) =>
        t.Equals("A", StringComparison.OrdinalIgnoreCase) ||
        t.Equals("a", StringComparison.OrdinalIgnoreCase) ||
        t.Equals("普攻", StringComparison.OrdinalIgnoreCase);

    private static bool TryParseAtRobotBasic(ref string t, out BattlefieldCombatAction action)
    {
        action = null!;
        if (!t.StartsWith('@')) return false;
        var body = t[1..].Trim();
        if (!body.EndsWith("A", StringComparison.OrdinalIgnoreCase) &&
            !body.EndsWith("a", StringComparison.OrdinalIgnoreCase))
            return false;
        if (TryParseNumberSuffix(body, out _, out var slot))
        {
            action = new BattlefieldCombatAction { IsBasicAttack = true, TargetSlot = slot };
            t = body;
            return true;
        }
        if (body.Equals("A", StringComparison.OrdinalIgnoreCase) ||
            body.EndsWith("机器人A", StringComparison.OrdinalIgnoreCase) ||
            body.EndsWith("机器人a", StringComparison.OrdinalIgnoreCase))
        {
            action = new BattlefieldCombatAction { IsBasicAttack = true };
            t = "A";
            return true;
        }
        return false;
    }
}
