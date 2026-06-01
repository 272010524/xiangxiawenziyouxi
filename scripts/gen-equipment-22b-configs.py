# -*- coding: utf-8 -*-
"""Generate equipment_realms.json and equipment_name_pools_by_level.json for phase 22B."""
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent / "data" / "assets" / "game"

BAND_NAMES = [
    (1, 10, "觉醒前期"),
    (11, 20, "觉醒中期"),
    (21, 30, "觉醒后期"),
    (31, 40, "通灵前期"),
    (41, 50, "通灵中期"),
    (51, 60, "通灵后期"),
    (61, 70, "脱凡前期"),
    (71, 80, "脱凡中期"),
    (81, 90, "脱凡后期"),
    (91, 100, "元婴境"),
    (101, 110, "化神境"),
    (111, 120, "渡劫境"),
    (121, 130, "太玄境"),
    (131, 140, "大乘境"),
    (141, 150, "合道境"),
    (151, 160, "地仙境"),
    (161, 170, "天仙境"),
    (171, 180, "金仙境"),
    (181, 190, "天道境"),
    (191, 200, "圣人境"),
    (201, 210, "空涅境"),
    (211, 220, "太乙境"),
    (221, 230, "天尊境"),
    (231, 240, "仙王境"),
    (241, 250, "仙帝境"),
    (251, 260, "道君境"),
    (261, 270, "道祖境"),
    (271, 280, "混沌境"),
    (281, 290, "神境.体衰"),
    (291, 300, "神境.煞衰"),
    (301, 310, "神境.命衰"),
    (311, 320, "神境.源衰"),
    (321, 330, "神境.魂衰"),
    (331, 340, "祖神境.开天"),
    (341, 350, "祖神境.造物"),
    (351, 360, "祖神境.传道"),
]


def stat_scale(min_lv: int, max_lv: int) -> float:
    mid = (min_lv + max_lv) / 2.0
    return round(1.0 + (mid - 1.0) / 359.0 * 3.0, 4)


def entry(name: str, realm: str, slot_cn: str, source=None, aliases=None, notes=None):
    d = {
        "name": name,
        "description": f"{name}，适合{realm}修士使用的{slot_cn}。",
    }
    if source:
        d["sourceName"] = source
    if aliases:
        d["aliases"] = aliases
    if notes:
        d["notes"] = notes
    return d


def gen_realms():
    bands = []
    for mn, mx, dn in BAND_NAMES:
        bands.append({
            "key": str(mn),
            "minLevel": mn,
            "maxLevel": mx,
            "displayName": dn,
            "statScale": stat_scale(mn, mx),
        })
    obj = {
        "schemaVersion": 1,
        "status": "active",
        "version": 2,
        "module": "equipment-realms",
        "realmBands": bands,
        "slots": ["weapon", "hat", "clothes", "bracelet", "belt", "shoes"],
        "forgeLevelCap": 360,
        "statScaleFormula": "1.0 + ((minLevel+maxLevel)/2 - 1) / 359 * 3.0",
    }
    path = ROOT / "equipment_realms.json"
    path.write_text(json.dumps(obj, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print("Wrote", path)


def w(band, slot, items):
    band.setdefault("slots", {})[slot] = items


def gen_name_pools():
    bands = []

    def band(min_lv, max_lv, realm, slots_dict):
        bands.append({
            "minLevel": min_lv,
            "maxLevel": max_lv,
            "realmName": realm,
            "slots": slots_dict,
        })

    r = lambda realm, slot_cn: realm  # noqa: E731

    # 1-30 觉醒境
    band(1, 30, "觉醒境", {
        "weapon": [entry("新手法杖", "觉醒境", "武器", source="新手法仗", aliases=["新手法仗"])],
        "armor": [entry("布甲", "觉醒境", "衣服")],
        "shoes": [entry("布靴", "觉醒境", "鞋子")],
    })

    # 31-60 通灵境
    band(31, 60, "通灵境", {
        "weapon": [entry("见习短杖", "通灵境", "武器")],
        "armor": [entry("白银战甲", "通灵境", "衣服")],
        "bracelet": [entry("金刚镯", "通灵境", "手镯")],
        "belt": [entry("金丝腰带", "通灵境", "腰带")],
        "helmet": [entry("金刚斗笠", "通灵境", "帽子")],
        "shoes": [entry("青云靴", "通灵境", "鞋子")],
    })

    # 61-90 脱凡境
    band(61, 90, "脱凡境", {
        "weapon": [entry("元素杖", "脱凡境", "武器", source="元素仗", aliases=["元素仗"])],
        "armor": [entry("云纹法衣", "脱凡境", "衣服")],
        "belt": [entry("清风腰带", "脱凡境", "腰带")],
        "helmet": [entry("星斗巾", "脱凡境", "帽子")],
        "shoes": [entry("逐月靴", "脱凡境", "鞋子")],
    })

    # 91-110
    band(91, 110, "元婴至化神", {
        "weapon": [
            entry("乾坤法杖", "元婴至化神", "武器"),
            entry("破虚剑", "元婴至化神", "武器"),
        ],
        "armor": [entry("琉璃宝衣", "元婴至化神", "衣服")],
        "belt": [entry("战神腰带", "元婴至化神", "腰带")],
        "bracelet": [entry("七星镯", "元婴至化神", "手镯")],
        "helmet": [entry("五岳冠", "元婴至化神", "帽子")],
        "shoes": [entry("逐日靴", "元婴至化神", "鞋子")],
    })

    # 111-130
    band(111, 130, "渡劫至太玄", {
        "weapon": [
            entry("奔雷剑", "渡劫至太玄", "武器"),
            entry("霞光法杖", "渡劫至太玄", "武器"),
            entry("斩月刀", "渡劫至太玄", "武器"),
            entry("离火枪", "渡劫至太玄", "武器"),
        ],
        "armor": [entry("流云羽衣", "渡劫至太玄", "衣服")],
        "belt": [entry("御魂腰带", "渡劫至太玄", "腰带")],
        "bracelet": [entry("聚灵引星镯", "渡劫至太玄", "手镯")],
        "helmet": [entry("混元巾", "渡劫至太玄", "帽子")],
        "shoes": [entry("天蚕靴", "渡劫至太玄", "鞋子")],
    })

    # 131-150
    band(131, 150, "大乘至合道", {
        "weapon": [
            entry("紫电枪", "大乘至合道", "武器"),
            entry("龙阳刀", "大乘至合道", "武器"),
            entry("冰痕剑", "大乘至合道", "武器"),
            entry("五行法杖", "大乘至合道", "武器"),
        ],
        "armor": [entry("龙麟铠甲", "大乘至合道", "衣服")],
        "bracelet": [entry("天道镯", "大乘至合道", "手镯")],
        "belt": [entry("龙鳞腰带", "大乘至合道", "腰带")],
        "helmet": [entry("五岳镇灵冠", "大乘至合道", "帽子")],
        "shoes": [entry("飞龙靴", "大乘至合道", "鞋子")],
    })

    # 151-170
    band(151, 170, "地仙至天仙", {
        "weapon": [
            entry("九天雷煌塔", "地仙至天仙", "武器"),
            entry("圣曦神剑", "地仙至天仙", "武器"),
            entry("冰轮丸", "地仙至天仙", "武器", notes="冰轮丸（刀）"),
            entry("鬼头法杖", "地仙至天仙", "武器"),
        ],
        "armor": [entry("云锦仙袍", "地仙至天仙", "衣服")],
        "belt": [entry("乾坤腰带", "地仙至天仙", "腰带")],
        "bracelet": [entry("玲珑手镯", "地仙至天仙", "手镯")],
        "helmet": [entry("羲和冠", "地仙至天仙", "帽子")],
        "shoes": [entry("破天靴", "地仙至天仙", "鞋子")],
    })

    # 171-190
    band(171, 190, "金仙至天道", {
        "weapon": [
            entry("夜语风枪", "金仙至天道", "武器"),
            entry("逐日神弓", "金仙至天道", "武器"),
            entry("长生剑", "金仙至天道", "武器"),
            entry("血影狂刀", "金仙至天道", "武器"),
            entry("灵机素女琴", "金仙至天道", "武器"),
        ],
        "armor": [entry("广袖流仙袍", "金仙至天道", "衣服")],
        "bracelet": [entry("星辉仙露镯", "金仙至天道", "手镯")],
        "helmet": [entry("雨润仙盔", "金仙至天道", "帽子")],
        "belt": [entry("金丝腰带", "金仙至天道", "腰带")],
        "shoes": [entry("天龙圣靴", "金仙至天道", "鞋子")],
    })

    # 191-210
    band(191, 210, "圣人至空涅", {
        "weapon": [
            entry("霄汉雷灵剑", "圣人至空涅", "武器"),
            entry("大日煌灭枪", "圣人至空涅", "武器"),
            entry("霜华刀", "圣人至空涅", "武器"),
            entry("幽冥噬魂琴", "圣人至空涅", "武器"),
            entry("万木长青杖", "圣人至空涅", "武器"),
        ],
        "armor": [entry("太虚仙衣", "圣人至空涅", "衣服")],
        "helmet": [entry("周天星斗冠", "圣人至空涅", "帽子")],
        "belt": [entry("神隐腰带", "圣人至空涅", "腰带")],
        "bracelet": [entry("九天玉环镯", "圣人至空涅", "手镯")],
        "shoes": [entry("踏云履", "圣人至空涅", "鞋子")],
    })

    # 211-220
    band(211, 220, "太乙境", {
        "weapon": [
            entry("紫电旋空杖", "太乙境", "武器"),
            entry("碧空剑", "太乙境", "武器"),
            entry("化血神刀", "太乙境", "武器"),
            entry("八荒火龙枪", "太乙境", "武器"),
            entry("万鹤松风琴", "太乙境", "武器"),
        ],
        "armor": [entry("天织宝衣", "太乙境", "衣服")],
        "bracelet": [entry("桃花沁月镯", "太乙境", "手镯")],
        "helmet": [entry("菩提冠", "太乙境", "帽子")],
        "belt": [entry("乾坤紫玉带", "太乙境", "腰带")],
        "shoes": [entry("凤羽战靴", "太乙境", "鞋子")],
    })

    # 221-230
    band(221, 230, "天尊境", {
        "weapon": [
            entry("玉清剑", "天尊境", "武器"),
            entry("幽冥斩魄刀", "天尊境", "武器"),
            entry("霜寒冰魄枪", "天尊境", "武器"),
            entry("离骚天问琴", "天尊境", "武器"),
            entry("碧落回声杖", "天尊境", "武器"),
            entry("霆华仙羽扇", "天尊境", "武器"),
        ],
        "armor": [entry("太极仙衣", "天尊境", "衣服")],
        "helmet": [entry("玄天冠", "天尊境", "帽子")],
        "bracelet": [entry("滔天神通镯", "天尊境", "手镯")],
        "belt": [entry("鲲鹏护腰", "天尊境", "腰带")],
        "shoes": [entry("仙灵靴", "天尊境", "鞋子")],
    })

    # 231-240
    band(231, 240, "仙王境", {
        "weapon": [
            entry("九天罡风枪", "仙王境", "武器"),
            entry("凝霜幻彩杖", "仙王境", "武器"),
            entry("幻影暗花刀", "仙王境", "武器"),
            entry("落霞孤鹜剑", "仙王境", "武器"),
            entry("紫薇帝星琴", "仙王境", "武器"),
        ],
        "armor": [entry("五彩霞衣", "仙王境", "衣服")],
        "helmet": [entry("虚空冠", "仙王境", "帽子")],
        "belt": [entry("乾坤带", "仙王境", "腰带")],
        "bracelet": [entry("九转玲珑手镯", "仙王境", "手镯")],
        "shoes": [entry("碧霞流云履", "仙王境", "鞋子")],
    })

    # 241-250
    band(241, 250, "仙帝境", {
        "weapon": [
            entry("雷罚帝琴", "仙帝境", "武器"),
            entry("大日昆仑枪", "仙帝境", "武器"),
            entry("冰龙乾坤剑", "仙帝境", "武器"),
            entry("紫灵毒月刀", "仙帝境", "武器"),
            entry("北斗七星杖", "仙帝境", "武器"),
        ],
        "armor": [entry("五色祥龙甲", "仙帝境", "衣服")],
        "helmet": [entry("始皇黑龙冠", "仙帝境", "帽子")],
        "bracelet": [entry("诗皇手镯", "仙帝境", "手镯")],
        "belt": [entry("紫气龙渊带", "仙帝境", "腰带")],
        "shoes": [entry("九阳神帝靴", "仙帝境", "鞋子")],
    })

    # 251-260
    band(251, 260, "道君境", {
        "weapon": [
            entry("紫煌雷劫枪", "道君境", "武器"),
            entry("阳神踏天刀", "道君境", "武器"),
            entry("先天清风剑", "道君境", "武器"),
            entry("天罡破军杖", "道君境", "武器"),
            entry("造化玉蝶琴", "道君境", "武器"),
        ],
        "armor": [entry("碧落惊天衣", "道君境", "衣服")],
        "helmet": [entry("太清鱼尾冠", "道君境", "帽子")],
        "belt": [entry("五行护元带", "道君境", "腰带")],
        "bracelet": [entry("乾坤阴阳镯", "道君境", "手镯")],
        "shoes": [entry("辟尘分光履", "道君境", "鞋子")],
    })

    # 261-270
    band(261, 270, "道祖境", {
        "weapon": [
            entry("雷狱龙屠杖", "道祖境", "武器"),
            entry("十方寂灭枪", "道祖境", "武器"),
            entry("虚空风灵剑", "道祖境", "武器"),
            entry("广汉冰月琴", "道祖境", "武器"),
            entry("紫帝龙魂刀", "道祖境", "武器"),
        ],
        "armor": [entry("太虚神甲", "道祖境", "衣服")],
        "helmet": [entry("上清芙蓉冠", "道祖境", "帽子")],
        "belt": [entry("辟邪镇魂带", "道祖境", "腰带")],
        "bracelet": [entry("紫霞仙芝镯", "道祖境", "手镯")],
        "shoes": [entry("乾坤天罡履", "道祖境", "鞋子")],
    })

    # 271-280
    band(271, 280, "混沌境", {
        "weapon": [
            entry("破界雷纹琴", "混沌境", "武器"),
            entry("祖阳诛仙剑", "混沌境", "武器"),
            entry("万象风神枪", "混沌境", "武器"),
            entry("六道离恨刀", "混沌境", "武器"),
            entry("毁灭之剑", "混沌境", "武器"),
            entry("乾天无极扇", "混沌境", "武器"),
        ],
        "armor": [entry("女娲补天袍", "混沌境", "衣服")],
        "helmet": [entry("玉清莲花冠", "混沌境", "帽子")],
        "belt": [entry("万象归一带", "混沌境", "腰带")],
        "bracelet": [entry("命运织梦镯", "混沌境", "手镯")],
        "shoes": [entry("精卫周天靴", "混沌境", "鞋子")],
    })

    obj = {
        "schemaVersion": 1,
        "status": "active",
        "version": 1,
        "module": "equipment-name-pools-by-level",
        "bands": bands,
    }
    path = ROOT / "equipment_name_pools_by_level.json"
    path.write_text(json.dumps(obj, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print("Wrote", path)


def gen_ancestor_draft():
    obj = {
        "schemaVersion": 1,
        "status": "draft",
        "version": 1,
        "module": "conquest-ancestor-set-names",
        "note": "征伐祖神套装名称池，仅 draft，不接入普通锻造/GM随机池",
        "slots": {
            "weapon": [
                entry("莽荒神雷刀", "祖神套装", "武器"),
                entry("无间逍遥扇", "祖神套装", "武器"),
                entry("大日涅槃枪", "祖神套装", "武器"),
                entry("沧寒鸣玉琴", "祖神套装", "武器"),
                entry("天璇元屠剑", "祖神套装", "武器"),
                entry("鸿蒙冰皇扇", "祖神套装", "武器"),
            ],
            "armor": [entry("八卦紫授仙衣", "祖神套装", "衣服", notes="八卦紫绶仙衣")],
            "helmet": [entry("玉清天元冠", "祖神套装", "帽子")],
            "belt": [entry("万法混天绫", "祖神套装", "腰带", notes="万法混天绫（腰带）")],
            "bracelet": [entry("九彩琉璃镯", "祖神套装", "手镯")],
            "shoes": [entry("夸父追日靴", "祖神套装", "鞋子")],
        },
    }
    path = ROOT / "conquest_ancestor_set_name_pools.json"
    path.write_text(json.dumps(obj, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print("Wrote", path)


if __name__ == "__main__":
    gen_realms()
    gen_name_pools()
    gen_ancestor_draft()
