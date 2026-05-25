using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Xiuxian.Game.Content.Models;

public sealed class HardMapsConfigFile
{
    [Browsable(false)]
    public int Version { get; set; } = 1;
    [Display(Name = "区域名称")]
    public string Zone { get; set; } = "困难秘境";
    [Display(Name = "地图列表")]
    public List<HardMapDef> Maps { get; set; } = [];
}

public sealed class HardMapDef
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int UnlockLevel { get; set; }
    public string Recommend { get; set; } = "";
    public string BossName { get; set; } = "";
    public long BossPower { get; set; }
    public int HardDungeonId { get; set; }
}

public sealed class EquipmentSetsConfigFile
{
    public int Version { get; set; } = 1;
    public List<EquipmentSetDef> Sets { get; set; } = [];
}

public sealed class EquipmentSetDef
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public string Theme { get; set; } = "";
    public int MinLevel { get; set; }
    public int PieceCount { get; set; } = 6;
    public List<EquipmentSetBonusTier> BonusTiers { get; set; } = [];
}

public sealed class EquipmentSetBonusTier
{
    public int Pieces { get; set; }
    public int AtkPct { get; set; }
    public int DefPct { get; set; }
    public int HpPct { get; set; }
}

public sealed class DivineWeaponsConfigFile
{
    [Browsable(false)]
    public int Version { get; set; } = 1;
    [Display(Name = "最低等级")]
    public int MinLevel { get; set; } = 360;
    [JsonPropertyName("tian_shen_bing")]
    [Display(Name = "天神兵")]
    public List<DivineWeaponDef> TianShenBing { get; set; } = [];
    [JsonPropertyName("mo_shen_bing")]
    [Display(Name = "魔神兵")]
    public List<DivineWeaponDef> MoShenBing { get; set; } = [];
}

public sealed class DivineWeaponDef
{
    [Display(Name = "主键")]
    [ReadOnly(true)]
    public string Key { get; set; } = "";
    [Display(Name = "名称")]
    public string Name { get; set; } = "";
    [Display(Name = "路线")]
    public string Path { get; set; } = "";
    [Display(Name = "锻造消耗")]
    public DivineForgeCost Forge { get; set; } = new();
    [Display(Name = "攻击")]
    public int Attack { get; set; }
    [Display(Name = "防御")]
    public int Defense { get; set; }
    [Display(Name = "生命")]
    public int Hp { get; set; }
    [Display(Name = "暴击率")]
    public int CritRate { get; set; }
    [Display(Name = "描述")]
    public string Desc { get; set; } = "";
}

public sealed class DivineForgeCost
{
    [Display(Name = "玄铁")]
    public int Xuantie { get; set; }
    [JsonPropertyName("taiyangshenshi")]
    [Display(Name = "太阳神石")]
    public int TaiyangShenshi { get; set; }
    [JsonPropertyName("chudunshenshi")]
    [Display(Name = "初盾神石")]
    public int ChudunShenshi { get; set; }
    [JsonPropertyName("canglanxuyu")]
    [Display(Name = "沧澜玄玉")]
    public int CanglanXuyu { get; set; }
    [JsonPropertyName("moshenxinjing")]
    [Display(Name = "魔神心经")]
    public int MoshenXinjing { get; set; }
    [JsonPropertyName("modao_fragment")]
    [Display(Name = "魔道碎片")]
    public int ModaoFragment { get; set; }
    [JsonPropertyName("shenlian_shi")]
    [Display(Name = "神炼石")]
    public int ShenlianShi { get; set; }
    [JsonPropertyName("fabao_benyuan")]
    [Display(Name = "法宝本源")]
    public int FabaoBenyuan { get; set; }
    [Display(Name = "灵石")]
    public long SpiritStones { get; set; }
}

public sealed class ZodiacConfigFile
{
    public int Version { get; set; } = 1;
    public int FragmentsRequired { get; set; } = 30;
    public List<ZodiacSignDef> Signs { get; set; } = [];
}

public sealed class ZodiacSignDef
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public string FragmentItemKey { get; set; } = "";
    public int GuardBonusPct { get; set; }
    public string Desc { get; set; } = "";
}

public sealed class EconomyConfigFile
{
    public int Version { get; set; } = 1;
    public long SpiritStonePerCrystal { get; set; } = 10000;
    public long CrystalPerTianJing { get; set; } = 100;
    public long TianJingPerXianYu { get; set; } = 10;
    public EconomyHireToken HireToken { get; set; } = new();
    public Dictionary<string, EconomyItemEffect> Effects { get; set; } = new();
}

public sealed class EconomyHireToken
{
    public string ItemKey { get; set; } = "guyongling";
    public string Name { get; set; } = "";
    public string Desc { get; set; } = "";
}

public sealed class EconomyItemEffect
{
    public string Type { get; set; } = "";
    public string Desc { get; set; } = "";
    public int Min { get; set; }
    public int Max { get; set; }
    public int SpiritStoneBonusPct { get; set; }
    public int DurationHours { get; set; }
    public long PenaltySpiritStones { get; set; }
    public int AssistBattles { get; set; }
    public int SuccessBonusPct { get; set; }
    [Display(Name = "额外法宝槽")]
    public int TreasureBonusSlots { get; set; }
}
