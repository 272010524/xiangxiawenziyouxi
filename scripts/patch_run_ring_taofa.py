import json

path = r"d:/xiuxian/data/assets/game/run_ring.json"
with open(path, encoding="utf-8") as f:
    d = json.load(f)

taofa = [
    {"type": "map_taofa", "minLevel": 1, "client": "镇倭校尉",
     "story": "有倭寇盘踞于【{map}】，疑是东倭流寇，请前往【跑环讨伐】保一方平安。", "desc": "地图讨伐"},
    {"type": "map_taofa", "minLevel": 31, "client": "征伐令使",
     "story": "【{map}】一带异兽横行，臭气熏天，请讨伐为民除害。", "desc": "地图讨伐"},
    {"type": "map_taofa", "minLevel": 61, "client": "东倭审判官",
     "story": "密报称【{map}】藏倭寇据点，需你亲往【跑环讨伐】清剿。", "desc": "地图讨伐"},
    {"type": "map_taofa", "minLevel": 91, "client": "昆仑斥候",
     "story": "【{map}】魔气骤升，请速往讨伐，勿使蔓延。", "desc": "地图讨伐"},
    {"type": "map_taofa", "minLevel": 131, "client": "仙盟书吏",
     "story": "仙盟悬赏：讨伐盘踞【{map}】的守关余孽（属性削弱，易讨伐）。", "desc": "地图讨伐"},
    {"type": "map_taofa", "minLevel": 171, "client": "都时粮官",
     "story": "粮道被【{map}】妖物阻断，请大仙【跑环讨伐】开路。", "desc": "地图讨伐"},
]
d["taskPool"].extend(taofa)
d["version"] = 4
with open(path, "w", encoding="utf-8") as f:
    json.dump(d, f, ensure_ascii=False, indent=2)
print("taofa tasks added", len(taofa))
