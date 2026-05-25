import json

path = r"d:\xiuxian\data\assets\game\run_ring.json"
with open(path, encoding="utf-8") as f:
    d = json.load(f)

def patch(t, client, story):
    t["client"] = client
    t["story"] = story

for t in d["taskPool"]:
    typ = t["type"]
    if typ == "submit_item":
        item = t.get("item", "")
        if item == "lingcao":
            patch(t, "无辜孩童", "山里孩童染瘟疫，征伐军急需灵草熬药，切勿耽搁。")
        elif item == "xiancao":
            patch(t, "前线医官", "仙草稀缺，医帐伤兵等着救命。")
        elif item == "xuantie":
            patch(t, "镇倭校尉", "熔铸刀剑修补城防，征集玄铁。")
        elif item == "weijianding_xianyuan":
            patch(t, "秘境引路人", "上交未鉴定的仙缘，供都时鉴宝阁判别。")
        elif item == "xinfa_canjuan":
            patch(t, "昆仑斥候", "心法残卷可助新兵领悟战诀。")
        elif item in ("zhuxueguo", "dixinshen"):
            patch(t, "前线医官", "珍稀药材，炼制伤药急需。")
        else:
            patch(t, "征伐令使", t["desc"].replace("上交", "前线征集"))
    elif typ == "submit_spirit_stones":
        patch(t, "都时粮官", "筹措军饷：" + t["desc"])
    elif typ == "afk_lilian":
        patch(t, "昆仑斥候", "持征伐令在战区历练，察敌情：" + t["desc"])
    elif typ == "explore_once":
        patch(t, "东倭审判官", "秘境探查一地，遇倭寇或异兽立刻回报。")
    elif typ == "alchemy_once":
        patch(t, "前线医官", "为伤兵炼制丹药：" + t["desc"])
    elif typ == "forge_once":
        patch(t, "镇倭校尉", "军械坊急需锻造：" + t["desc"])
    elif typ == "dungeon_once":
        patch(t, "征伐令使", "副本魔物阻断粮道：" + t["desc"])
    elif typ == "free":
        patch(t, "废墟难民", "聆听委托人嘱托，签字画押即可。")
    else:
        patch(t, "征伐令使", t["desc"])

d["version"] = 3
with open(path, "w", encoding="utf-8") as f:
    json.dump(d, f, ensure_ascii=False, indent=2)
print("ok", len(d["taskPool"]))
