namespace Xiuxian.Game.Content.Models;

public sealed class KunlunDonationItemsConfigFile
{
    public int Version { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int DailyResetHour { get; set; }
    public int DefaultDailyLimit { get; set; } = 20;
    public Dictionary<string, int> EquipmentGradeFeathers { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public List<KunlunDonationCategoryConfig> Categories { get; set; } = [];
}

public sealed class KunlunDonationCategoryConfig
{
    public string Key { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public List<KunlunDonationPageConfig> Pages { get; set; } = [];
}

public sealed class KunlunDonationPageConfig
{
    public int Page { get; set; } = 1;
    public string Title { get; set; } = "";
    public List<KunlunDonationEntryConfig> Entries { get; set; } = [];
}

public sealed class KunlunDonationEntryConfig
{
    public int ListIndex { get; set; }
    public string Label { get; set; } = "";
    public int FeathersPerUnit { get; set; }
    public int DailyLimit { get; set; }
    public string? ItemKey { get; set; }
    public string? FilterTag { get; set; }
}

public sealed class KunlunExchangeShopConfigFile
{
    public int Version { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public string Currency { get; set; } = "kunlunContribution";
    public List<KunlunShopEntryConfig> Entries { get; set; } = [];
}

public sealed class KunlunShopEntryConfig
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int Cost { get; set; }
    public string GrantType { get; set; } = "item";
    public string GrantKey { get; set; } = "";
    public int GrantCount { get; set; } = 1;
}

public sealed class KunlunReputationRewardsConfigFile
{
    public int Version { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int ReputationCap { get; set; } = 80000;
    public int ReputationChestMin { get; set; } = 15;
    public int ReputationChestMax { get; set; } = 25;
    public string ReputationChestItemKey { get; set; } = "kunlun_box";
    public string WeeklyClaimCommand { get; set; } = "领取昆仑山";
    public List<KunlunReputationTierConfig> Tiers { get; set; } = [];
}

public sealed class KunlunReputationTierConfig
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public int MinRep { get; set; }
    public int MaxRep { get; set; }
    public KunlunWeeklyRewardConfig? WeeklyRewards { get; set; }
}

public sealed class KunlunWeeklyRewardConfig
{
    public int KunlunContribution { get; set; }
    public Dictionary<string, int> Items { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}
