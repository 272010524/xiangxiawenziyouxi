using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Daily;
using Xiuxian.Game.Abstractions.LifeSkills;
using Xiuxian.Game.Abstractions.RunRing;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.Zhengfa;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.LifeSkills;

public sealed class LifeSkillService(XiuxianDbContext db, GameConfigStore config, IDailyService daily, IRunRingService runRing) : ILifeSkillService
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };
    private const int MaxSkillLevel = 100;

    private static readonly List<GatherAreaDef> HerbAreas =
    [
        new(1, "灵草仙居", 51, 1, "灵草收益", "初品丹药所需材料", true,
        [
            new(1, "zhuxueguo", "朱血果", "初品聚灵修为丹:", "low"),
            new(2, "julingcao", "聚灵草", "初品聚灵修为丹:", "low"),
            new(3, "yinye_cao", "银叶草", "初品悟道丹:", "low"),
            new(4, "ningshen_hua", "凝神花", "初品悟道丹:", "low"),
            new(5, "yanzhiyun", "胭脂云", "初品长春丹:", "low"),
            new(6, "longxiancao", "龙涎草", "初品龙虎丹:", "low"),
            new(7, "liulihua", "琉璃花", "初品坚韧丹:", "low"),
            new(8, "hunyinguo", "魂婴果", "元婴丹:", "low")
        ]),
        new(2, "天澜草原", 81, 11, "灵草收益", "中品丹药所需材料", false,
        [
            new(9, "xiangsi_hongmei", "相思红梅", "静灵丹:", "low"),
            new(10, "shuilinglian", "水灵莲", "风影丹:", "low"),
            new(11, "yehuo_honglian", "业火红莲", "烈阳丹:", "low"),
            new(12, "niepan_cao", "涅槃草", "宝玄丹:", "low"),
            new(13, "dixinshen", "地心参", "中品聚灵丹:", "low"),
            new(14, "yinlianhua", "银莲花", "中品聚灵丹:", "low")
        ]),
        new(3, "丹霞洞", 101, 21, "仙草收益", "中品丹药所需材料", false,
        [
            new(15, "huoqiguo", "活气果", "中品感悟丹:", "low"),
            new(16, "bingjingxuelian", "冰晶雪莲", "中品感悟丹:", "low"),
            new(17, "lanyancao", "蓝焰草", "中品长春丹:", "low"),
            new(18, "tianxin_honglian", "天心红莲", "中品龙虎丹:", "low"),
            new(19, "tongtianju", "通天菊", "中品坚韧丹:", "low"),
            new(20, "leijie_lingzhi", "雷劫灵芝", "避雷丹:", "low")
        ]),
        new(4, "药王峰", 121, 31, "灵草收益", "上品丹药所需材料", false,
        [
            new(21, "huanglinghua", "凰灵花", "上品培元丹:", "high"),
            new(22, "chilingtianzhi", "赤灵天芝", "上品龙元丹:", "high"),
            new(23, "gongdejianlian", "功德金莲", "上品耐久丹:", "high"),
            new(24, "bibotianlian", "碧波天莲", "上品疾风丹:", "high"),
            new(25, "juqihua", "聚气花", "上品聚灵丹:", "high"),
            new(26, "jiuyouxuelian", "九幽雪莲", "上品聚灵丹:", "high")
        ]),
        new(5, "蓬莱秘境", 151, 51, "仙草收益", "上品丹药所需材料", false,
        [
            new(27, "jinyangzhi", "金阳芝", "上品悟道丹:", "high"),
            new(28, "zhudanhua", "朱丹花", "上品悟道丹:", "high"),
            new(29, "biguangteng", "碧光藤", "上品长春丹:", "high"),
            new(30, "tianhuojinlian", "天火金莲", "上品龙虎丹:", "high"),
            new(31, "fusangshenmu", "扶桑神木", "上品坚韧丹:", "high"),
            new(32, "fenghuoliuli", "凤火琉璃", "洗髓丹:", "high")
        ]),
        new(6, "洞天秘园", 191, 71, "仙草收益", "仙、神品丹药所需材料", false,
        [
            new(33, "hanshanyoulian", "寒山幽莲", "仙品培元丹:", "high"),
            new(34, "huanjingteng", "幻晶藤", "仙品龙元丹:", "high"),
            new(35, "jinwushenshu", "金乌神树", "仙品耐久丹:", "high"),
            new(36, "huanyuejiuxinglian", "幻月九星莲", "仙品疾风丹:", "high"),
            new(37, "lingcai_xianlian", "灵彩仙莲", "天元培灵丹:", "high"),
            new(38, "jiuxiao_jiangxue", "九霄降雪", "天元培灵丹:", "high")
        ]),
        new(7, "瑶池仙宫", 241, 100, "仙草收益", "仙、神品丹药所需材料", false,
        [
            new(39, "lansebianxianhua", "蓝色彼岸花", "神品长春丹:", "high"),
            new(40, "tianchi_huaguo", "天池花果", "神品龙元丹:", "high"),
            new(41, "putigushu", "菩提古树", "神品坚韧丹:", "high"),
            new(42, "xingchen_luxin", "星辰露芯", "神品耐久丹:", "high"),
            new(43, "jiyang_tianxiang", "极阳天香", "神品耐久丹:", "high"),
            new(44, "hongmeng_shenghua", "鸿蒙圣花", "鸿蒙造化丹:", "high"),
            new(45, "zaohua_qinglian", "造化青莲", "鸿蒙造化丹:", "high")
        ])
    ];

    private static readonly List<GatherAreaDef> MineAreas =
    [
        new(1, "毒蛇山脉", 61, 1, "玄铁收益", "觉醒境-化神境装备矿石（1-110）", false,
        [
            new(1, "xuanbingtie", "玄冰铁", "装备矿石（1-30）", "ore"),
            new(2, "qingwengang", "青纹钢", "装备矿石（31-60）", "ore"),
            new(3, "xingchensha", "星辰砂", "装备矿石（61-90）", "ore")
        ]),
        new(2, "星铁矿区", 91, 11, "玄铁收益", "渡劫境-天仙境装备矿石（111-170）", false,
        [
            new(4, "bingjingtie", "冰晶铁", "装备矿石（90-110）", "ore"),
            new(5, "wanyantujing", "万岩土晶", "装备矿石（111-130）", "ore"),
            new(6, "taiyinxuantie", "太阴玄铁", "装备矿石（131-150）", "ore")
        ]),
        new(3, "暗窟灵脉", 131, 31, "玄铁收益", "金仙境-天尊境装备矿石（171-200）", false,
        [
            new(7, "xianleilvj", "仙泪绿晶", "装备矿石（151-170）", "ore"),
            new(8, "zixuanjing", "紫玄晶", "装备矿石（171-190）", "ore"),
            new(9, "lieyangxuanjing", "烈阳玄晶", "装备矿石（171-190）", "ore"),
            new(10, "shenguangshi", "圣光石", "装备矿石（191-210）", "ore"),
            new(11, "lanyingshi", "蓝萤石", "装备矿石（191-210）", "ore")
        ]),
        new(4, "灵晶宝山", 161, 51, "玄铁收益", "神王境-圣人境装备矿石（201-230）", false,
        [
            new(12, "taiyangshenshi", "太阳神石", "装备矿石（211-220）", "ore"),
            new(13, "moshenxinjing", "魔神心晶", "装备矿石（211-220）", "ore"),
            new(14, "xingchenyunshi", "星辰陨石", "装备矿石（221-230）", "ore"),
            new(15, "tianhuogengjin", "天火庚金", "装备矿石（221-230）", "ore")
        ]),
        new(5, "陨石深渊", 191, 71, "玄铁收益", "圣祖境-鸿蒙境装备矿石（231-270）", false,
        [
            new(16, "chiyanjing", "赤炎灵晶", "装备矿石（231-240）", "ore"),
            new(17, "canglanxuyu", "沧澜玄玉", "装备矿石（231-240）", "ore"),
            new(18, "lanxingshi", "蓝星石", "装备矿石（241-250）", "ore"),
            new(19, "xingchenlingjing", "星辰灵晶", "装备矿石（241-250）", "ore"),
            new(20, "dayushenshi", "大禹神石", "装备矿石（241-250）", "ore"),
            new(21, "longxuejing", "龙血晶", "装备矿石（251-260）", "ore"),
            new(22, "ziyoumingjing", "紫幽冥晶", "装备矿石（251-260）", "ore"),
            new(23, "xukongyuntie", "虚空陨铁", "装备矿石（251-260）", "ore")
        ]),
        new(6, "星际矿区", 231, 100, "玄铁收益", "混沌境和法宝装备矿石（261-270）", false,
        [
            new(24, "hundunshenshi", "混沌神石", "装备矿石（261-270）", "ore"),
            new(25, "jiuxiaolongyu", "九霄龙玉", "装备矿石（261-270）", "ore"),
            new(26, "shikongjiaonang", "时空胶囊", "装备矿石（261-270）", "ore"),
            new(27, "wucaishenshi", "五彩神石", "装备矿石（261-270）", "ore"),
            new(28, "qicaishenshi", "七彩神石", "法宝矿石", "ore"),
            new(29, "xiantianxirang", "先天息壤", "法宝矿石", "ore"),
            new(30, "yuansujingkuang", "元素晶矿", "法宝矿石", "ore")
        ])
    ];

    private static readonly List<AlchemyDef> Alchemy =
    [
        new(1, "初品聚灵丹", "pill_chupin_juling", 1, "cult", 5, 70, 100, new() { ["lingcao"] = 10, ["zhuxueguo"] = 1, ["julingcao"] = 1 }),
        new(2, "初品悟道丹", "pill_chupin_wudao", 1, "insight", 5, 70, 100, new() { ["lingcao"] = 10, ["yinye_cao"] = 1, ["ningshen_hua"] = 1 }),
        new(3, "中品聚灵丹", "pill_zhongpin_juling", 11, "cult", 5, 50, 80, new() { ["lingcao"] = 100, ["dixinshen"] = 2, ["yinlianhua"] = 2 }),
        new(4, "中品悟道丹", "pill_zhongpin_wudao", 21, "insight", 5, 50, 80, new() { ["lingcao"] = 100, ["huoqiguo"] = 2, ["bingjingxuelian"] = 2 }),
        new(5, "上品聚灵丹", "pill_shangpin_juling", 31, "cult", 5, 30, 80, new() { ["lingcao"] = 200, ["juqihua"] = 3, ["jiuyouxuelian"] = 3 }),
        new(6, "上品悟道丹", "pill_shangpin_wudao", 51, "insight", 5, 30, 80, new() { ["lingcao"] = 200, ["jinyangzhi"] = 3, ["zhudanhua"] = 3 }),
        new(7, "初品长春丹", "pill_chupin_changchun", 1, "hp", 117, 70, 100, new() { ["lingcao"] = 40, ["yanzhiyun"] = 3 }, "生命+4"),
        new(8, "初品龙虎丹", "pill_chupin_julong", 1, "atk", 117, 70, 100, new() { ["lingcao"] = 40, ["longxiancao"] = 3 }, "攻击+2"),
        new(9, "初品坚韧丹", "pill_chupin_jianren", 1, "def", 117, 70, 100, new() { ["lingcao"] = 40, ["liulihua"] = 3 }, "防御+2"),
        new(10, "化婴丹", "huayingdan", 1, "none", 99, 70, 100, new() { ["lingcao"] = 60, ["hunyinguo"] = 3 }),
        new(11, "静灵丹", "pill_jingling", 11, "hit", 72, 50, 80, new() { ["lingcao"] = 100, ["xiangsi_hongmei"] = 4 }, "命中+3"),
        new(12, "风影丹", "pill_fengying", 11, "dodge", 72, 50, 80, new() { ["lingcao"] = 100, ["shuilinglian"] = 4 }, "闪避+3"),
        new(13, "烈阳丹", "pill_lieyang", 11, "crit", 72, 50, 80, new() { ["lingcao"] = 100, ["yehuo_honglian"] = 4 }, "暴击+3"),
        new(14, "宝玄丹", "pill_baoxuan", 11, "res", 72, 50, 80, new() { ["lingcao"] = 100, ["niepan_cao"] = 4 }, "韧性+3"),
        new(15, "中品长春丹", "pill_zhongpin_changchun", 21, "hp", 72, 50, 80, new() { ["lingcao"] = 150, ["lanyancao"] = 4 }, "生命+8"),
        new(16, "中品龙虎丹", "pill_zhongpin_julong", 21, "atk", 72, 50, 80, new() { ["lingcao"] = 150, ["tianxin_honglian"] = 4 }, "攻击+4"),
        new(17, "中品坚韧丹", "pill_zhongpin_jianren", 21, "def", 72, 50, 80, new() { ["lingcao"] = 150, ["tongtianju"] = 4 }, "防御+4"),
        new(18, "避雷丹", "pill_bilei", 21, "none", 99, 50, 80, new() { ["lingcao"] = 200, ["leijie_lingzhi"] = 5 }),
        new(19, "上品培元丹", "pill_shangpin_peiyuan", 31, "con", 44, 30, 80, new() { ["lingcao"] = 250, ["huanglinghua"] = 6 }, "体质+1"),
        new(20, "上品龙元丹", "pill_shangpin_longyuan", 31, "str", 44, 30, 80, new() { ["lingcao"] = 250, ["chilingtianzhi"] = 6 }, "力量+1"),
        new(21, "上品耐久丹", "pill_shangpin_naijiu", 31, "end", 44, 30, 80, new() { ["lingcao"] = 250, ["gongdejianlian"] = 6 }, "耐力+1"),
        new(22, "上品疾风丹", "pill_shangpin_jifeng", 31, "agi", 44, 30, 80, new() { ["lingcao"] = 250, ["bibotianlian"] = 6 }, "敏捷+1"),
        new(23, "上品长春丹", "pill_shangpin_changchun", 51, "hp", 44, 30, 80, new() { ["lingcao"] = 400, ["biguangteng"] = 7 }, "生命+12"),
        new(24, "上品龙虎丹", "pill_shangpin_julong", 51, "atk", 44, 30, 80, new() { ["lingcao"] = 400, ["tianhuojinlian"] = 7 }, "攻击+6"),
        new(25, "上品坚韧丹", "pill_shangpin_jianren", 51, "def", 44, 30, 80, new() { ["lingcao"] = 400, ["fusangshenmu"] = 7 }, "防御+6"),
        new(26, "洗髓丹", "pill_xisui", 51, "potential", 44, 30, 80, new() { ["lingcao"] = 500, ["fenghuoliuli"] = 9 }, "潜能+2"),
        new(27, "仙品培元丹", "pill_xianpin_peiyuan", 71, "con", 27, 10, 50, new() { ["lingcao"] = 1000, ["hanshanyoulian"] = 10 }, "体质+3"),
        new(28, "仙品龙元丹", "pill_xianpin_longyuan", 71, "str", 27, 10, 50, new() { ["lingcao"] = 1000, ["huanjingteng"] = 10 }, "力量+3"),
        new(29, "仙品耐久丹", "pill_xianpin_naijiu", 71, "end", 27, 10, 50, new() { ["lingcao"] = 1000, ["jinwushenshu"] = 10 }, "耐力+3"),
        new(30, "仙品疾风丹", "pill_xianpin_jifeng", 71, "agi", 27, 10, 50, new() { ["lingcao"] = 1000, ["huanyuejiuxinglian"] = 10 }, "敏捷+3"),
        new(31, "鸿蒙造化丹", "pill_hongmeng_zaohua", 100, "potential", 15, 5, 40, new() { ["lingcao"] = 2000, ["hongmeng_shenghua"] = 8, ["zaohua_qinglian"] = 8 }, "潜能+10"),
        new(32, "仙品长春丹", "pill_xianpin_changchun", 71, "hp", 27, 10, 50, new() { ["lingcao"] = 1000, ["lingjing_xianpu"] = 10 }, "生命+40"),
        new(33, "仙品龙虎丹", "pill_xianpin_julong", 71, "atk", 27, 10, 50, new() { ["xiancao"] = 1000, ["bilin_jiujuehua"] = 10 }, "攻击+20"),
        new(34, "仙品坚韧丹", "pill_xianpin_jianren", 71, "def", 27, 10, 50, new() { ["lingcao"] = 1000, ["jiuyang_xiancao"] = 10 }, "防御+20"),
        new(35, "天元培灵丹", "pill_tianyuan_peiling", 71, "spirit", 27, 10, 50, new() { ["xiancao"] = 1000, ["lingcai_xianlian"] = 10, ["jiuxiao_jiangxue"] = 10 }, "灵力+20"),
        new(36, "神品长春丹", "pill_shenpin_changchun", 100, "hp", 15, 5, 40, new() { ["lingcao"] = 2000, ["lansebianxianhua"] = 18 }, "生命+100"),
        new(37, "神品龙元丹", "pill_shenpin_longyuan", 100, "atk", 15, 5, 40, new() { ["xiancao"] = 2000, ["tianchi_huaguo"] = 18 }, "攻击+50"),
        new(38, "神品坚韧丹", "pill_shenpin_jianren", 100, "def", 15, 5, 40, new() { ["lingcao"] = 2000, ["putigushu"] = 18 }, "防御+50"),
        new(39, "神品耐久丹", "pill_shenpin_naijiu", 100, "end", 15, 5, 40, new() { ["lingcao"] = 2000, ["xingchen_luxin"] = 9, ["jiyang_tianxiang"] = 9 }, "耐力+6"),
        new(40, "混沌开天丹", "pill_hundun_kaitian", 100, "level", 3, 5, 40, new() { ["lingcao"] = 3000, ["hundun_shenlian"] = 12, ["chuangshi_shenglian"] = 12, ["qibao_miaoshu"] = 12 }, "等级+1")
    ];

    public async Task<string> FormatLifeSkillsAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return ZhengfaTexts.NeedRegister;
        return $"""
            @{DisplayName(p)}
            ====⛏挖矿等级：{p.MineLevel} ⛏====
            攻击+{p.MineLevel * 4}  经验值:{p.MineExp}/{ExpNeed(p.MineLevel)}
            水晶加成：{p.MineLevel * 42}%  
            ====🌿采药等级：{p.HerbLevel}🌿====
            防御+{p.HerbLevel * 5}  经验值:{p.HerbExp}/{ExpNeed(p.HerbLevel)}
            仙草加成：{p.HerbLevel * 53}%  
            ====🔨锻造等级：{p.ForgeLevel}🔨====
            生命+{p.ForgeLevel * 6}  经验值:{p.ForgeExp}/{ExpNeed(p.ForgeLevel)}
            锻造成功率加成：{p.ForgeLevel * 0.2:F1}%+0%
            强化成功率加成：{p.ForgeLevel * 0.1:F1}%+0%
            锻造鼎：初始锻造鼎
            ====⚗炼丹等级：{p.AlchemyLevel}⚗====
            经验值:{p.AlchemyExp}/{ExpNeed(p.AlchemyLevel)}
            炼丹成功率加成：{p.AlchemyLevel * 0.2:F1}%+0%
            双倍丹药率：{p.AlchemyLevel * 0.05:F1}%+0%
            炼丹炉：初始炼丹炉
            ====🎣钓鱼等级：1🎣====
            经验值:0/{ExpNeed(1)}
            钓鱼成功率加成：0.2%+5%
            钓竿：懒人鱼竿
            ===============
            🍫精力:{p.Energy}/{GetMaxEnergy(p)}
            ===============
            【挖矿区域】查看可挖矿区域
            【采药区域】查看可采药区域
            【锻造背包】查看详细背包
            【丹药背包】查看合成公式
            """;
    }

    public async Task<string> FormatMiningAreasAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var sb = new StringBuilder();
        sb.AppendLine($"@{DisplayName(p)}");
        sb.AppendLine("====⛏采矿区域⛏====");
        foreach (var a in MineAreas)
        {
            sb.AppendLine($"{a.Id}.{a.Name}");
            sb.AppendLine($"需等级（{a.MinLevel}）采矿等级：{a.MinSkillLevel}");
            sb.AppendLine(a.Hint);
            sb.AppendLine();
        }
        sb.AppendLine("=================");
        sb.AppendLine("发送【移动挖矿#编号】进入地图");
        return sb.ToString().TrimEnd();
    }

    public async Task<string> FormatHerbAreasAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var sb = new StringBuilder();
        sb.AppendLine($"@{DisplayName(p)}");
        sb.AppendLine("====⛏采药区域⛏====");
        foreach (var a in HerbAreas)
        {
            sb.AppendLine($"{a.Id}.{a.Name}");
            sb.AppendLine($"需等级（{a.MinLevel}）采药等级：{a.MinSkillLevel}");
            sb.AppendLine($"出现:{a.Hint}");
            sb.AppendLine();
        }
        sb.AppendLine("=================");
        sb.AppendLine("发送【移动采药#编号】进入地图");
        return sb.ToString().TrimEnd();
    }

    public async Task<(bool Ok, string Reply)> MoveMineAreaAsync(string wxId, int areaId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (p.AfkType == "采药") return (false, $"@{DisplayName(p)}\n❌你正在采药中,请先结束采药再前往挖矿地图");
        if (!string.IsNullOrEmpty(p.AfkType)) return (false, $"@{DisplayName(p)}\n❌请先结束{p.AfkType}状态");
        var area = MineAreas.FirstOrDefault(x => x.Id == areaId);
        if (area is null) return (false, $"@{DisplayName(p)}\n❌该区域不存在");
        if (p.Level < area.MinLevel) return (false, $"@{DisplayName(p)}\n❌修为等级不够，无法到达");
        if (p.MineLevel < area.MinSkillLevel) return (false, $"@{DisplayName(p)}\n❌采矿等级不够，无法到达");
        p.CurrentMineAreaId = areaId;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, FormatMineAreaDetail(p, area));
    }

    public async Task<(bool Ok, string Reply)> MoveHerbAreaAsync(string wxId, int areaId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (p.AfkType == "采药") return (false, $"@{DisplayName(p)}\n❌请先结束采药状态! 再进行移动地图");
        if (!string.IsNullOrEmpty(p.AfkType)) return (false, $"@{DisplayName(p)}\n❌请先结束{p.AfkType}状态");
        var area = HerbAreas.FirstOrDefault(x => x.Id == areaId);
        if (area is null) return (false, $"@{DisplayName(p)}\n❌该区域不存在");
        if (p.Level < area.MinLevel) return (false, $"@{DisplayName(p)}\n❌修为等级不够，无法到达");
        if (p.HerbLevel < area.MinSkillLevel) return (false, $"@{DisplayName(p)}\n❌采药等级不够，无法到达");
        p.CurrentHerbAreaId = areaId;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, FormatHerbAreaDetail(p, area));
    }

    public async Task<(bool Ok, string Reply)> MineOnceAsync(string wxId, int slot, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (p.AfkType == "采药") return (false, $"@{DisplayName(p)}\n❌请先结束采药状态");
        var entry = MineAreas.SelectMany(a => a.Drops.Select(d => (Area: a, Drop: d))).FirstOrDefault(x => x.Drop.No == slot);
        if (entry.Drop is null) return (false, $"@{DisplayName(p)}\n❌编号不存在");
        if (p.CurrentMineAreaId != entry.Area.Id) return (false, $"@{DisplayName(p)}\n❌请先移动到对应矿区");
        if (!TrySpendEnergy(p, config.LifeSkills.EnergyCostMinePerAction)) return (false, $"@{DisplayName(p)}\n❌精力不足");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var amount = Random.Shared.Next(1, 4);
        InventoryHelper.Add(inv, entry.Drop.Key, amount);
        AddSkillExp(p, "mine", GatherExpPerHour(p.MineLevel));
        InventoryHelper.Save(p, inv);
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"@{DisplayName(p)}\n⛏采集获得{entry.Drop.Name}×{amount}，采矿经验+{GatherExpPerHour(p.MineLevel)}");
    }

    public async Task<(bool Ok, string Reply)> HerbOnceAsync(string wxId, int slot, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (!string.IsNullOrEmpty(p.AfkType)) return (false, $"@{DisplayName(p)}\n❌请先结束{p.AfkType}状态");
        var entry = HerbAreas.SelectMany(a => a.Drops.Select(d => (Area: a, Drop: d))).FirstOrDefault(x => x.Drop.No == slot);
        if (entry.Drop is null) return (false, $"@{DisplayName(p)}\n❌编号不存在");
        if (p.CurrentHerbAreaId != entry.Area.Id) return (false, $"@{DisplayName(p)}\n❌请先移动到对应采药地图");
        if (!TrySpendEnergy(p, config.LifeSkills.EnergyCostHerbPerAction)) return (false, $"@{DisplayName(p)}\n❌精力不足");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var amount = Random.Shared.Next(1, 4);
        InventoryHelper.Add(inv, entry.Drop.Key, amount);
        AddSkillExp(p, "herb", GatherExpPerHour(p.HerbLevel));
        InventoryHelper.Save(p, inv);
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"@{DisplayName(p)}\n🌿采集获得{entry.Drop.Name}×{amount}，采药经验+{GatherExpPerHour(p.HerbLevel)}");
    }

    public async Task<string> FormatAlchemyBagAsync(string wxId, int page, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return ZhengfaTexts.NeedRegister;
        if (page > 10) return $"@{DisplayName(p)}\n❌丹药背包最多为10";
        page = Math.Clamp(page, 1, 10);
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var daily = ParseDaily(p.PillDailyJson);
        var recipes = Alchemy.Skip((page - 1) * 4).Take(page == 10 ? 4 : 4).ToList();
        var sb = new StringBuilder();
        sb.AppendLine($"@{DisplayName(p)}");
        sb.AppendLine("=====🧙丹药背包🧙=====");
        foreach (var r in recipes)
        {
            sb.Append($"🧉{r.Id}.{r.Name}:{InventoryHelper.Get(inv, r.Output)}个");
            if (!string.IsNullOrWhiteSpace(r.EffectText)) sb.Append($"  {r.EffectText}");
            sb.AppendLine();
            foreach (var (key, need) in r.Cost)
            {
                var icon = key is "lingcao" or "xiancao" ? "🌿" : "💐";
                sb.AppendLine($"{icon}{ItemName(key)}[{InventoryHelper.Get(inv, key)}/{need}]");
            }
            if (r.DailyLimit < 99)
                sb.AppendLine($"♻已使用[{daily.GetValueOrDefault(r.Output)}/{r.DailyLimit}]");
            sb.AppendLine("-----------------------");
        }
        sb.AppendLine("=================");
        if (page < 10) sb.AppendLine($"【丹药背包#{page + 1}】进行翻页");
        sb.AppendLine("【炼丹#编号】进行炼丹");
        sb.AppendLine("【批量炼丹#编号#数量】进行批量炼丹");
        sb.AppendLine("【丹药】快速查看已有丹药");
        sb.AppendLine("【丹药#编号】使用丹药");
        sb.AppendLine("【丹药#编号#数量】批量使用丹药");
        return sb.ToString().TrimEnd();
    }

    public async Task<string> FormatMyPillsAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var lines = Alchemy.Where(r => InventoryHelper.Get(inv, r.Output) > 0)
            .Select(r => $"{r.Id}.{r.Name}:{InventoryHelper.Get(inv, r.Output)}个");
        var body = lines.Any() ? string.Join("\n", lines) : "暂无丹药";
        return $"@{DisplayName(p)}\n=====🧙我的丹药🧙=====\n{body}\n=================\n【丹药背包】查看配方";
    }

    public Task<(bool Ok, string Reply)> AlchemyAsync(string wxId, int recipeId, CancellationToken cancellationToken = default) =>
        BatchAlchemyAsync(wxId, recipeId, 1, cancellationToken);

    public async Task<(bool Ok, string Reply)> BatchAlchemyAsync(string wxId, int recipeId, int count, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        count = Math.Clamp(count, 1, 999);
        var recipe = Alchemy.FirstOrDefault(x => x.Id == recipeId);
        if (recipe is null) return (false, $"@{DisplayName(p)}\n❌配方不存在");
        if (p.AlchemyLevel < recipe.MinLevel) return (false, $"@{DisplayName(p)}\n❌炼丹等级需{recipe.MinLevel}");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var success = 0;
        var failed = 0;
        var doubled = 0;
        var energyCost = config.LifeSkills.EnergyCostAlchemy;
        for (var i = 0; i < count; i++)
        {
            if (p.Energy < energyCost) break;
            if (!HasCost(inv, recipe.Cost)) break;
            var rate = Math.Min(recipe.CapPct, recipe.BasePct + p.AlchemyLevel * 0.2) / 100.0;
            var ok = Random.Shared.NextDouble() < rate;
            if (ok)
            {
                InventoryHelper.TryConsume(inv, recipe.Cost);
                p.Energy -= energyCost;
                success++;
                var add = recipe.Count;
                var doubleRate = p.AlchemyLevel * 0.0005;
                if (Random.Shared.NextDouble() < doubleRate)
                {
                    add += recipe.Count;
                    doubled++;
                }
                InventoryHelper.Add(inv, recipe.Output, add);
                AddSkillExp(p, "alchemy", AlchemyExp(recipe));
            }
            else
            {
                failed++;
                InventoryHelper.Add(inv, "feidan", 1);
                AddSkillExp(p, "alchemy", Math.Max(1, AlchemyExp(recipe) / 3));
            }
        }
        if (success == 0 && failed == 0) return (false, $"@{DisplayName(p)}\n❌所需药材不足");
        InventoryHelper.Save(p, inv);
        await db.SaveChangesAsync(cancellationToken);
        await daily.RecordTaskAsync(wxId, "alchemy", success + failed, cancellationToken);
        for (var i = 0; i < success + failed; i++) await runRing.RecordAlchemyAsync(wxId, cancellationToken);
        return (true, $"@{DisplayName(p)}\n⚗炼丹完成【{recipe.Name}】\n✅成功:{success}次  ❌失败:{failed}次\n🎲触发双倍:{doubled}次\n🍫剩余精力:{p.Energy}/{GetMaxEnergy(p)}");
    }

    public async Task<string> FormatForgeBagAsync(string wxId, int page = 1, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return ZhengfaTexts.NeedRegister;
        if (page > 4) return $"@{DisplayName(p)}\n❌锻造背包存在最大为锻造背包#4";
        var inv = InventoryHelper.Parse(p.InventoryJson);
        if (page == 4)
        {
            return $"""
                @{DisplayName(p)}
                =====🧙锻造背包🧙=====
                🧙‍♂261级-270级
                💠玄铁[{InventoryHelper.Get(inv, "xuantie")}/1500]
                🪨龙血晶[{InventoryHelper.Get(inv, "longxuejing")}/11]
                🪨紫幽冥晶[{InventoryHelper.Get(inv, "ziyoumingjing")}/11]
                🪨虚空陨铁[{InventoryHelper.Get(inv, "xukongyuntie")}/11]
                -----------------------
                🧙‍♂271级
                💠玄铁[{InventoryHelper.Get(inv, "xuantie")}/1800]
                🪨混沌神石[{InventoryHelper.Get(inv, "hundunshenshi")}/13]
                🪨九霄龙玉[{InventoryHelper.Get(inv, "jiuxiaolongyu")}/13]
                🪨时空胶囊[{InventoryHelper.Get(inv, "shikongjiaonang")}/13]
                🪨五彩神石[{InventoryHelper.Get(inv, "wucaishenshi")}/13]
                -----------------------
                🧙‍♂法宝
                💠玄铁[{InventoryHelper.Get(inv, "xuantie")}/2000]
                🪨七彩神石[{InventoryHelper.Get(inv, "qicaishenshi")}/16]
                🪨先天息壤[{InventoryHelper.Get(inv, "xiantianxirang")}/16]
                🪨元素晶矿[{InventoryHelper.Get(inv, "yuansujingkuang")}/16]
                =================
                【锻造背包#4】翻页（4/4）
                【锻造#境界#装备类型】如【锻造#91#剑】
                """;
        }
        var ranges = page switch
        {
            1 => "1级-90级",
            2 => "91级-170级",
            _ => "171级-260级"
        };
        return $"@{DisplayName(p)}\n=====🧙锻造背包🧙=====\n🧙‍♂{ranges}\n💠玄铁[{InventoryHelper.Get(inv, "xuantie")}/按装备阶级消耗]\n=================\n【锻造背包#{page + 1}】翻页（{page}/4）\n【锻造#境界#装备类型】如【锻造#91#剑】";
    }

    public async Task<(bool Ok, string Reply)> ForgeAsync(string wxId, int recipeId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        return await ForgeByRealmSlotAsync(wxId, recipeId.ToString(), "剑", cancellationToken);
    }

    public async Task<(bool Ok, string Reply)> ForgeByRealmSlotAsync(string wxId, string realmKey, string slotType, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (!TrySpendEnergy(p, config.LifeSkills.EnergyCostForge)) return (false, $"@{DisplayName(p)}\n❌精力不足");
        AddSkillExp(p, "forge", 8);
        await db.SaveChangesAsync(cancellationToken);
        await daily.RecordTaskAsync(wxId, "forge", 1, cancellationToken);
        await runRing.RecordForgeAsync(wxId, cancellationToken);
        return (true, $"@{DisplayName(p)}\n🔨锻造完成，锻造经验+8\n当前锻造等级:{p.ForgeLevel}");
    }

    public async Task<(bool Ok, string Reply)> UsePillAsync(string wxId, int recipeId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var recipe = Alchemy.FirstOrDefault(x => x.Id == recipeId);
        if (recipe is null) return (false, $"@{DisplayName(p)}\n❌丹药编号无效");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        if (InventoryHelper.Get(inv, recipe.Output) < 1) return (false, $"@{DisplayName(p)}\n❌背包中没有该丹药");
        var used = ParseDaily(p.PillDailyJson);
        if (used.GetValueOrDefault(recipe.Output) >= recipe.DailyLimit)
            return (false, $"@{DisplayName(p)}\n❌今日服用已达上限");
        inv[recipe.Output]--;
        used[recipe.Output] = used.GetValueOrDefault(recipe.Output) + 1;
        ApplyPill(p, recipe);
        InventoryHelper.Save(p, inv);
        p.PillDailyJson = JsonSerializer.Serialize(used, JsonOpts);
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"@{DisplayName(p)}\n🧉服用【{recipe.Name}】成功（今日{used[recipe.Output]}/{recipe.DailyLimit}）");
    }

    public async Task<(bool Ok, string Reply)> StartMineAfkAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (p.AfkType == "采药") return (false, $"@{DisplayName(p)}\n❌请先结束采药状态");
        if (!string.IsNullOrEmpty(p.AfkType)) return (false, $"@{DisplayName(p)}\n❌请先结束{p.AfkType}状态");
        var area = MineAreas.FirstOrDefault(x => x.Id == p.CurrentMineAreaId) ?? MineAreas[0];
        p.AfkType = "挖矿";
        p.AfkMapId = area.Id;
        p.AfkStartedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, StartText(p, "挖矿"));
    }

    public async Task<(bool Ok, string Reply)> StartHerbAfkAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (!string.IsNullOrEmpty(p.AfkType)) return (false, $"@{DisplayName(p)}\n❌请先结束{p.AfkType}状态");
        var area = HerbAreas.FirstOrDefault(x => x.Id == p.CurrentHerbAreaId) ?? HerbAreas[0];
        p.AfkType = "采药";
        p.AfkMapId = area.Id;
        p.AfkStartedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, StartText(p, "采药"));
    }

    public Task<(bool Ok, string Reply)> EndMineAfkAsync(string wxId, CancellationToken cancellationToken = default) =>
        EndGatherAfkAsync(wxId, "挖矿", cancellationToken);

    public Task<(bool Ok, string Reply)> EndHerbAfkAsync(string wxId, CancellationToken cancellationToken = default) =>
        EndGatherAfkAsync(wxId, "采药", cancellationToken);

    public async Task<(bool Ok, string? Reply)> TryAutoSettleGatherAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p?.AfkType is not ("挖矿" or "采药")) return (false, null);
        var (ok, reply) = await EndGatherAfkAsync(wxId, p.AfkType, cancellationToken);
        return (ok, reply);
    }

    public async Task<(bool Ok, string Reply)> GmSetLifeSkillAsync(string wxId, string skillName, int level, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        level = Math.Clamp(level, 1, MaxSkillLevel);
        switch (skillName)
        {
            case "采药": p.HerbLevel = level; p.HerbExp = 0; break;
            case "采矿":
            case "挖矿": p.MineLevel = level; p.MineExp = 0; break;
            case "锻造": p.ForgeLevel = level; p.ForgeExp = 0; break;
            case "炼丹": p.AlchemyLevel = level; p.AlchemyExp = 0; break;
            default: return (false, $"@{DisplayName(p)}\n❌生活技能不存在");
        }
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"@{DisplayName(p)}\n✅已设置{skillName}等级为{level}");
    }

    public async Task<(bool Ok, string Reply)> GmSetGatherStartedAsync(string wxId, string type, TimeSpan elapsed, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (type is not ("采药" or "挖矿")) return (false, $"@{DisplayName(p)}\n❌只支持采药或挖矿");
        p.AfkType = type;
        p.AfkMapId = type == "采药" ? p.CurrentHerbAreaId : p.CurrentMineAreaId;
        p.AfkStartedAt = DateTimeOffset.UtcNow - elapsed;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"@{DisplayName(p)}\n✅已模拟{type}状态，已持续{FormatDuration(elapsed)}");
    }

    private async Task<(bool Ok, string Reply)> EndGatherAfkAsync(string wxId, string type, CancellationToken cancellationToken)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (p.AfkType != type || p.AfkStartedAt is null) return (false, $"@{DisplayName(p)}\n❌当前未在{type}");
        var elapsed = DateTimeOffset.UtcNow - p.AfkStartedAt.Value;
        if (elapsed > TimeSpan.FromHours(config.LifeSkills.MaxAfkHours)) elapsed = TimeSpan.FromHours(config.LifeSkills.MaxAfkHours);
        var fullHours = Math.Min(config.LifeSkills.MaxAfkHours, Math.Max(0, (int)Math.Floor(elapsed.TotalHours)));
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var skillLevel = type == "采药" ? p.HerbLevel : p.MineLevel;
        var baseKey = type == "采药" ? "lingcao" : "xuantie";
        var baseName = type == "采药" ? "灵草" : "玄铁";
        var baseYield = fullHours * BaseYieldPerHour(skillLevel);
        if (baseYield > 0) InventoryHelper.Add(inv, baseKey, baseYield);
        var area = type == "采药"
            ? HerbAreas.FirstOrDefault(x => x.Id == (p.AfkMapId ?? p.CurrentHerbAreaId))
            : MineAreas.FirstOrDefault(x => x.Id == (p.AfkMapId ?? p.CurrentMineAreaId));
        var materialText = "未获得材料";
        if (area is not null && fullHours > 0)
        {
            var amount = fullHours * MaterialYieldPerHour(skillLevel, area.Drops.First().Grade);
            foreach (var d in area.Drops)
                InventoryHelper.Add(inv, d.Key, amount);
            materialText = string.Join("、", area.Drops.Select(d => $"{d.Name}×{amount}"));
        }
        var exp = GatherExpPerHour(skillLevel) * Math.Max(1, fullHours);
        if (type == "采药") AddSkillExp(p, "herb", exp);
        else AddSkillExp(p, "mine", exp);
        var cultBase = (long)(p.Level * 80L * elapsed.TotalHours);
        var insightBase = type == "采药" ? (long)(p.Level * 40L * elapsed.TotalHours) : 0;
        var stones = (long)(p.Level * 12L * elapsed.TotalHours);
        p.Cultivation += cultBase;
        p.Insight += insightBase;
        p.SpiritStones += stones;
        InventoryHelper.Save(p, inv);
        ClearAfk(p);
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"""
            @{DisplayName(p)}
            ⏹结束{type}，{type}{FormatDuration(elapsed)}
            🧘🏻‍♂获得修为：{cultBase}
            🧠获得感悟：{insightBase}
            🟨获得灵石：{stones}
            🌿获得{baseName}：{baseYield}
            👜获得材料：{materialText}
            🎓{type}经验+{exp}
            """);
    }

    private string FormatHerbAreaDetail(PlayerEntity p, GatherAreaDef area)
    {
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var sb = new StringBuilder();
        sb.AppendLine($"@{DisplayName(p)}");
        sb.AppendLine($"====⛏{area.Name}⛏====");
        sb.AppendLine($"{area.YieldLabel}:20/小时");
        sb.AppendLine();
        string? group = null;
        foreach (var d in area.Drops)
        {
            if (group != d.Group)
            {
                if (area.UseSeparators) sb.AppendLine("-----------------");
                sb.AppendLine(d.Group);
                group = d.Group;
            }
            sb.AppendLine($"{d.No}.{d.Name}:{InventoryHelper.Get(inv, d.Key)}个");
        }
        sb.AppendLine("=================");
        sb.AppendLine("【采药#编号】挖掘对应编号的药材");
        return sb.ToString().TrimEnd();
    }

    private string FormatMineAreaDetail(PlayerEntity p, GatherAreaDef area)
    {
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var sb = new StringBuilder();
        sb.AppendLine($"@{DisplayName(p)}");
        sb.AppendLine($"====⛏{area.Name}⛏====");
        sb.AppendLine($"{area.YieldLabel}：20/小时");
        sb.AppendLine();
        foreach (var d in area.Drops)
        {
            sb.AppendLine($"{d.No}.{d.Name}:{InventoryHelper.Get(inv, d.Key)}个");
            sb.AppendLine(d.Group);
            sb.AppendLine();
        }
        sb.AppendLine("=================");
        sb.AppendLine("发送【挖矿#编号】挖掘对应编号的矿石");
        return sb.ToString().TrimEnd();
    }

    private static string StartText(PlayerEntity p, string type)
    {
        var now = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(8));
        return $"""
            @{DisplayName(p)}
            ✅已成功开始{type}
            🕐开始时间：{now:HH:mm}
            🆙当前延时令牌：0个，最长{type}12小时

            🔍发送【状态】查看当前状态
            ⏸发送【结束{type}】停止{type}
            """;
    }

    private static void ApplyPill(PlayerEntity p, AlchemyDef r)
    {
        switch (r.Effect)
        {
            case "con": p.PotConstitution += r.Id >= 27 ? 3 : 1; break;
            case "str": p.PotStrength += r.Id >= 28 ? 3 : 1; break;
            case "end": p.PotEndurance += r.Id >= 29 ? 3 : 1; break;
            case "agi": p.PotAgility += r.Id >= 30 ? 3 : 1; break;
            case "potential": p.UnallocatedPotential += r.Id == 31 ? 10 : 2; break;
            case "level": p.Level += 1; break;
        }
    }

    private static bool HasCost(Dictionary<string, int> inv, Dictionary<string, int> cost) =>
        cost.All(x => InventoryHelper.Get(inv, x.Key) >= x.Value);

    private void AddSkillExp(PlayerEntity p, string skill, int exp)
    {
        switch (skill)
        {
            case "mine": p.MineExp = AddExp(p.MineLevel, p.MineExp, exp, out var ml); p.MineLevel = ml; break;
            case "herb": p.HerbExp = AddExp(p.HerbLevel, p.HerbExp, exp, out var hl); p.HerbLevel = hl; break;
            case "forge": p.ForgeExp = AddExp(p.ForgeLevel, p.ForgeExp, exp, out var fl); p.ForgeLevel = fl; break;
            case "alchemy": p.AlchemyExp = AddExp(p.AlchemyLevel, p.AlchemyExp, exp, out var al); p.AlchemyLevel = al; break;
        }
    }

    private static int AddExp(int level, int current, int add, out int newLevel)
    {
        newLevel = Math.Clamp(level, 1, MaxSkillLevel);
        if (newLevel >= MaxSkillLevel) return 0;
        current += add;
        while (newLevel < MaxSkillLevel && current >= ExpNeed(newLevel))
        {
            current -= ExpNeed(newLevel);
            newLevel++;
        }
        return newLevel >= MaxSkillLevel ? 0 : current;
    }

    private static int ExpNeed(int level)
    {
        if (level >= MaxSkillLevel) return 999_999_999;
        if (level <= 1) return 5;
        if (level >= 99) return 5000;
        var decade = (level - 1) / 10;
        var baseNeed = 5 + decade * decade * 45 + level * (decade + 8);
        return Math.Min(5000, Math.Max(5, baseNeed));
    }

    private static int GatherExpPerHour(int level) => (int)Math.Round(2 + (Math.Clamp(level, 1, 99) - 1) * (68.0 / 98.0));
    private static int BaseYieldPerHour(int level) => (int)Math.Round(20 + (Math.Clamp(level, 1, 100) - 1) * (1313.0 / 99.0));
    private static int MaterialYieldPerHour(int level, string grade)
    {
        var top = grade == "high" ? 8 : 11;
        return (int)Math.Round(2 + (Math.Clamp(level, 1, 100) - 1) * ((top - 2.0) / 99.0));
    }
    private static int AlchemyExp(AlchemyDef r) => r.MinLevel switch { >= 100 => 80, >= 71 => 50, >= 51 => 35, >= 31 => 25, >= 11 => 15, _ => 8 };
    private int GetMaxEnergy(PlayerEntity p) => Math.Min(config.LifeSkills.EnergyCap, p.Level > 180 ? config.LifeSkills.EnergyBase + (p.Level - 180) * config.LifeSkills.EnergyPerLevelAfter180 : config.LifeSkills.EnergyBase);
    private bool TrySpendEnergy(PlayerEntity p, int cost) { if (p.Energy < cost) return false; p.Energy -= cost; return true; }
    private static Dictionary<string, int> ParseDaily(string json) => InventoryHelper.Parse(json);
    private static void ClearAfk(PlayerEntity p) { p.AfkType = null; p.AfkMapId = null; p.AfkStartedAt = null; }
    private static string DisplayName(PlayerEntity p) => p.NickName ?? p.Id.ToString();
    private static string FormatDuration(TimeSpan t) => t.TotalHours >= 1 ? $"{(int)t.TotalHours}时{t.Minutes}分" : t.TotalMinutes >= 1 ? $"{t.Minutes}分{t.Seconds}秒" : $"{Math.Max(0, t.Seconds)}秒";
    private static string ItemName(string key) => HerbAreas.SelectMany(x => x.Drops).Concat(MineAreas.SelectMany(x => x.Drops)).FirstOrDefault(x => x.Key == key)?.Name
        ?? Alchemy.FirstOrDefault(x => x.Output == key)?.Name
        ?? key switch { "lingcao" => "灵草", "xiancao" => "仙草", "xuantie" => "玄铁", "feidan" => "废丹", _ => key };
    private async Task<PlayerEntity?> RequirePlayer(string wxId, CancellationToken ct) =>
        await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);

    private sealed record GatherAreaDef(int Id, string Name, int MinLevel, int MinSkillLevel, string YieldLabel, string Hint, bool UseSeparators, List<GatherDropDef> Drops);
    private sealed record GatherDropDef(int No, string Key, string Name, string Group, string Grade);
    private sealed record AlchemyDef(int Id, string Name, string Output, int MinLevel, string Effect, int DailyLimit, int BasePct, int CapPct, Dictionary<string, int> Cost, string EffectText = "", int Count = 1);
}
