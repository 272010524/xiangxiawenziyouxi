namespace Xiuxian.Game.Core.Zhengfa;

/// <summary>征伐文字世界叙事（战斗、地图、挂机，统一口吻）。</summary>
public static class ZhengfaNarratives
{
    private static readonly string[] BossOpeners =
    [
        "残旗仍在风中猎猎，",
        "废墟深处传来低沉战鼓，",
        "神魔余烬未冷，",
        "征伐令光芒一闪，"
    ];

    private static readonly string[] AttackLines =
    [
        "你踏前一步，征伐真气凝于掌锋",
        "你借势翻身，刀光贴着地面斩出",
        "你默念心法，灵力化作战意洪流",
        "你掐诀引雷，轰鸣声中直取敌首"
    ];

    private static readonly string[] SkillLines =
    [
        "招式贯体而出，如长枪贯日",
        "灵纹炸裂，战气化作漫天星屑",
        "法诀连变，敌阵灵光应声碎裂",
        "一声长啸，征伐真意压向敌阵"
    ];

    private static readonly string[] MoveMapLines =
    [
        "风尘扑面，你已踏入",
        "征伐令微亮，指引你抵达",
        "前方战意升腾，你步入",
        "残垣与烽火之间，你来到"
    ];

    private static readonly string[] LianliStartLines =
    [
        "你席地调息，于战火余烬间淬炼修为",
        "你沿古道前行，以战养修，征伐不止",
        "你守关打坐，任灵潮拍岸，修为缓缓攀升",
        "你埋首历练，刀光剑影皆化作修行资粮"
    ];

    public static string BossChallengeIntro(string mapName, string bossName, long bossHp, long bossAtk) =>
        $"""
            {Pick(BossOpeners)}【{mapName}】的守关者现身！
            ================
            👹{mapName}·{bossName}
            🩸生命：{bossHp}
            🗡攻击：{bossAtk}
            🛡防御：{bossAtk / 2}
            ================
            @我 发 A 或 boss#A，或发已学技能名
            ❗︎此战为即时征伐，回血技能无法回复战内生命
            """;

    public static string AttackNarrative(string enemyName, string? skillName, bool crit)
    {
        var verb = skillName is null ? Pick(AttackLines) : Pick(SkillLines);
        var label = skillName ?? "征伐普攻";
        var mark = crit ? "暴击💥" : "🗡";
        return $"""
            🧙【你】{verb}，{label}直取【{enemyName}】要害！
            造成{mark}
            """;
    }

    public static string EnemyCounter(string enemyName, long dmg) =>
        $"👹【{enemyName}】嘶吼反击，战气擦过身侧，对你造成🗡{dmg}点伤害";

    public static string BossWin(string bossName, string? nextMap) =>
        $"""
            战旗卷起烟尘，【{bossName}】轰然倒下！
            征伐再进一步，可【移动地图#编号】或于当前图【历练】
            {(string.IsNullOrEmpty(nextMap) ? "" : $"下一战区：【{nextMap}】")}
            """;

    public static string MoveMap(string mapName, string? recommend) =>
        $"{Pick(MoveMapLines)}【{mapName}】{(string.IsNullOrEmpty(recommend) ? "" : $"（推荐{recommend}）")}\n可【历练】【挑战BOSS】【秘境#地图编号】探索";

    public static string StartLilian(string mapName, int maxHours) =>
        $"""
            {Pick(LianliStartLines)}
            🗺地点：{mapName}
            ⏳单次上限：{maxHours}小时（延时令可延至24小时）
            【状态】查看进度，【结束历练】结算收益
            """;

    public static string SecretRealm(string mapName) =>
        $"🌀秘境开启，你踏入【{mapName}】深处，元婴神识扫过残阵与遗宝……";

    private static string Pick(string[] arr) => arr[Random.Shared.Next(arr.Length)];
}
