using System.Text;
using System.Text.RegularExpressions;

namespace Xiuxian.Game.Content.Admin;

/// <summary>将 PascalCase / 常见英文属性名转为中文标签（Display 与目录表之后的最终回退）。</summary>
public static partial class ConfigLabelHumanizer
{
    private static readonly Dictionary<string, string> FullNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["MoShenBing"] = "魔神兵",
        ["TianShenBing"] = "天神兵",
        ["RealmTiers"] = "境界档位",
        ["DailyExploreLimit"] = "每日探索上限",
        ["ExploreCostDivinePower"] = "探索消耗神力",
        ["LevelUpCostCultivation"] = "升级消耗修为",
        ["MaxDivinePower"] = "神力上限",
        ["MinPlayerLevel"] = "最低玩家等级",
        ["AffixCrystalCost"] = "洗练水晶消耗",
        ["AffixStoneCost"] = "洗练灵石消耗",
        ["AffixStatPercentPerLevel"] = "词缀每级属性%",
        ["MaxAffixLevel"] = "词缀最高等级",
        ["RefineCrystalCost"] = "精炼水晶消耗",
        ["RefineStoneCost"] = "精炼灵石消耗",
        ["SpiritStones"] = "灵石",
        ["TaiyangShenshi"] = "太阳神石",
        ["ChudunShenshi"] = "初盾神石",
        ["CanglanXuyu"] = "沧澜玄玉",
        ["MoshenXinjing"] = "魔神心经",
        ["ModaoFragment"] = "魔道碎片",
        ["ShenlianShi"] = "神炼石",
        ["FabaoBenyuan"] = "法宝本源",
        ["CritRate"] = "暴击率",
        ["BossPower"] = "首领战力",
        ["BossName"] = "首领名称",
        ["HardDungeonId"] = "困难副本编号",
        ["UnlockLevel"] = "解锁等级",
        ["PieceCount"] = "套装件数",
        ["BonusTiers"] = "套装加成档位",
        ["FragmentsRequired"] = "所需碎片数",
        ["FragmentItemKey"] = "碎片物品键",
        ["GuardBonusPct"] = "守护加成%",
        ["SpiritStonePerCrystal"] = "灵石兑灵晶",
        ["CrystalPerTianJing"] = "灵晶兑天晶",
        ["TianJingPerXianYu"] = "天晶兑仙玉",
        ["HireToken"] = "雇佣令",
        ["AllowedCurrencies"] = "允许货币",
        ["AllowedItemCategories"] = "允许物品分类",
        ["UnidentifiedItem"] = "未鉴定仙缘物品",
        ["GraduateRewards"] = "出师奖励",
        ["GraduateContribution"] = "出师贡献",
        ["MasterBonusPercent"] = "师父加成%",
        ["MaxDisciples"] = "最大弟子数",
    };

    private static readonly Dictionary<string, string> Tokens = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Daily"] = "每日", ["Explore"] = "探索", ["Limit"] = "上限", ["Cost"] = "消耗",
        ["Cultivation"] = "修为", ["Level"] = "等级", ["Min"] = "最低", ["Max"] = "最高",
        ["Player"] = "玩家", ["Divine"] = "神", ["Power"] = "战力", ["Attack"] = "攻击",
        ["Defense"] = "防御", ["Def"] = "防御", ["Atk"] = "攻击", ["Hp"] = "生命",
        ["Crit"] = "暴击", ["Rate"] = "率", ["Desc"] = "描述", ["Forge"] = "锻造",
        ["Affix"] = "词缀", ["Refine"] = "精炼", ["Stone"] = "石", ["Stones"] = "灵石",
        ["Crystal"] = "水晶", ["Tier"] = "阶", ["Pills"] = "丹药", ["Realm"] = "境界",
        ["Name"] = "名称", ["Key"] = "键", ["Id"] = "编号", ["Version"] = "版本",
        ["Count"] = "数量", ["Output"] = "产出", ["Slot"] = "部位", ["Bonus"] = "加成",
        ["Percent"] = "百分比", ["Pct"] = "%", ["Seconds"] = "秒", ["Hours"] = "小时",
        ["Hour"] = "小时", ["Minute"] = "分钟", ["Day"] = "日", ["Week"] = "周",
        ["Reward"] = "奖励", ["Rewards"] = "奖励", ["Merit"] = "功勋", ["Guild"] = "宗门",
        ["Register"] = "报名", ["Battle"] = "战斗", ["Battles"] = "场次", ["Win"] = "胜利",
        ["Lose"] = "失败", ["Member"] = "成员", ["Pool"] = "池", ["Share"] = "分成",
        ["Tax"] = "税", ["Occupier"] = "占领者", ["Winner"] = "胜者", ["Title"] = "称号",
        ["Loot"] = "掉落", ["Chance"] = "概率", ["Base"] = "基础", ["Death"] = "死亡",
        ["Cooldown"] = "冷却", ["Reset"] = "重置", ["Start"] = "开始", ["Duration"] = "时长",
        ["Order"] = "订单", ["Fee"] = "手续费", ["Open"] = "开放", ["Allowed"] = "允许",
        ["Currency"] = "货币", ["Categories"] = "分类", ["Item"] = "物品", ["Items"] = "物品",
        ["Weight"] = "权重", ["Boss"] = "首领", ["Bosses"] = "首领", ["Map"] = "地图",
        ["Maps"] = "地图", ["Zone"] = "区域", ["Unlock"] = "解锁", ["Recommend"] = "推荐",
        ["Set"] = "套装", ["Sets"] = "套装", ["Theme"] = "主题", ["Piece"] = "件",
        ["Pieces"] = "件数", ["Sign"] = "生肖", ["Signs"] = "生肖", ["Fragment"] = "碎片",
        ["Fragments"] = "碎片", ["Guard"] = "守护", ["Effect"] = "效果", ["Effects"] = "效果",
        ["Type"] = "类型", ["Penalty"] = "惩罚", ["Assist"] = "协助", ["Success"] = "成功",
        ["Energy"] = "体力", ["Mine"] = "采矿", ["Herb"] = "采药", ["Alchemy"] = "炼丹",
        ["Afk"] = "挂机", ["Exp"] = "经验", ["Per"] = "每", ["After"] = "后",
        ["Action"] = "次", ["Craft"] = "制作", ["Cap"] = "上限", ["Areas"] = "区域",
        ["Drops"] = "掉落", ["Drop"] = "掉落", ["Entry"] = "条目", ["Entries"] = "条目",
        ["Recipe"] = "配方", ["Recipes"] = "配方", ["Shop"] = "商店", ["Offer"] = "商品",
        ["Page"] = "页", ["Rank"] = "段位", ["Task"] = "任务", ["Tasks"] = "任务",
        ["Pet"] = "灵宠", ["Pets"] = "灵宠", ["Fish"] = "鱼", ["Fishing"] = "钓鱼",
        ["Tower"] = "塔", ["Floor"] = "层", ["Treasure"] = "宝物", ["Path"] = "路线",
        ["Stage"] = "阶段", ["Game"] = "玩法", ["Choice"] = "选项", ["Root"] = "灵根",
        ["Element"] = "元素", ["Skill"] = "技能", ["Skills"] = "技能", ["Fruit"] = "道果",
        ["Constitution"] = "体质", ["Garden"] = "灵园", ["Seed"] = "种子", ["Spec"] = "专精",
        ["Specialization"] = "专精", ["Heart"] = "心法", ["Method"] = "功法",
        ["Expedition"] = "远征", ["Arena"] = "竞技场", ["Partner"] = "道侣",
        ["Dungeon"] = "副本", ["Dungeons"] = "副本", ["Hard"] = "困难",
        ["World"] = "世界", ["Ore"] = "矿石", ["Tiers"] = "档位",
        ["Vein"] = "灵脉", ["Cave"] = "洞府", ["Array"] = "阵法", ["Insight"] = "悟性",
        ["Cult"] = "修为", ["Upgrade"] = "升级", ["Nobility"] = "爵位",
        ["Paradise"] = "洞天", ["Endgame"] = "终局", ["Charm"] = "魅力",
        ["Xian"] = "仙", ["Nu"] = "奴", ["Bound"] = "绑定",
        ["Tian"] = "天", ["Jing"] = "晶", ["Yu"] = "玉", ["Horn"] = "号角",
        ["Move"] = "移动", ["Switch"] = "切换",
        ["Challenge"] = "挑战", ["Match"] = "匹配", ["Wilderness"] = "野外",
        ["Duel"] = "切磋", ["Command"] = "指令", ["Disabled"] = "失效",
        ["Xuan"] = "玄", ["Tie"] = "铁", ["Mo"] = "魔", ["Shen"] = "神", ["Bing"] = "兵",
        ["Lian"] = "炼", ["Shi"] = "石", ["Dao"] = "道", ["Ben"] = "本",
        ["Tai"] = "太", ["Yang"] = "阳", ["Chu"] = "初", ["Dun"] = "盾",
        ["Cang"] = "沧", ["Lan"] = "澜", ["Xin"] = "心",
        ["Fa"] = "法", ["Bao"] = "宝", ["Spirit"] = "灵", ["Unidentified"] = "未鉴定",
        ["Input"] = "投入", ["Price"] = "价格", ["Buy"] = "购买",
        ["Sell"] = "出售", ["List"] = "列表", ["Size"] = "大小",
        ["Required"] = "需要", ["Attempts"] = "次数", ["Contest"] = "争夺",
        ["Defender"] = "守护者", ["Slots"] = "席位",
    };

    public static string Humanize(string memberName)
    {
        if (string.IsNullOrWhiteSpace(memberName))
            return memberName;
        if (FullNames.TryGetValue(memberName, out var full))
            return full;
        if (ConfigPropertyLabelCatalog.TryGet(memberName, out var cat))
            return cat;

        var parts = SplitPascalCase(memberName);
        if (parts.Count == 0)
            return memberName;

        var sb = new StringBuilder();
        foreach (var part in parts)
        {
            if (Tokens.TryGetValue(part, out var zh))
                sb.Append(zh);
            else
                sb.Append(part);
        }

        return sb.Length > 0 ? sb.ToString() : memberName;
    }

    private static List<string> SplitPascalCase(string name)
    {
        var parts = new List<string>();
        foreach (Match m in PascalCaseRegex().Matches(name))
        {
            var s = m.Value;
            if (s.Length > 0)
                parts.Add(s);
        }

        return parts;
    }

    [GeneratedRegex(@"[A-Z]+(?=[A-Z][a-z]|[0-9]|\b)|[A-Z]?[a-z]+|[0-9]+")]
    private static partial Regex PascalCaseRegex();
}
