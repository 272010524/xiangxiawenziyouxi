namespace Xiuxian.Game.Core.Zhengfa;

/// <summary>征伐世界统一文案（勿照搬仙途原文）。</summary>
public static class ZhengfaTexts
{
    /// <summary>单服名称（全库玩家即同服）。</summary>
    public const string ServerName = "时都";

    public const string NeedRegister =
        "❌请先发送【注册#昵称#性别】，其次【选择基础灵根#金/木/水/火/土系】踏入征伐世界";

    public const string RegisterFormatError =
        "❌格式错误，请核对昵称和性别是否完善，有无特殊符号\n正确示例：【注册#洛神#女】";

    public const string NeedBasicRoot =
        "❌请先【选择基础灵根#金/木/水/火/土系】再操作";

    public const string VariantRootFormatError =
        "❌格式错误，变异灵根请选择雷/阳/风/冰/暗五系！\n示例：【选择变异灵根#雷】";

    public const string SkillRootMismatch =
        "❌格式错误，请变异灵根或选择相对应灵根技能！";

    public const string CombatRootMismatch =
        "❌灵根不符合，请切换灵根并习得相对技能";

    public static string FormatError(string detail) => $"❌{detail}";

    public static bool IsValidDisplayName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return false;
        name = name.Trim();
        if (name.Length is < 2 or > 12) return false;
        return name.All(c => char.IsLetterOrDigit(c) || c is >= '\u4e00' and <= '\u9fff');
    }

    public static bool IsValidGender(string? gender) =>
        gender is "男" or "女";
}
