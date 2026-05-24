using System.Text.Json;
using Xiuxian.Game.Content.Models;
using Xiuxian.Infrastructure.Paths;

namespace Xiuxian.Game.Content;

public sealed class GameConfigStore
{
    private readonly DataPaths _paths;
    private readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };

    public RealmsConfigFile Realms { get; private set; } = new();
    public MapsConfigFile Maps { get; private set; } = new();
    public ExpLevelsConfigFile ExpLevels { get; private set; } = new();
    public LifeSkillsConfigFile LifeSkills { get; private set; } = new();
    public GatheringAreasFile Mining { get; private set; } = new();
    public GatheringAreasFile Herbs { get; private set; } = new();
    public ItemsConfigFile Items { get; private set; } = new();
    public AlchemyRecipesFile Alchemy { get; private set; } = new();
    public ForgeRecipesFile Forge { get; private set; } = new();
    public DungeonsConfigFile Dungeons { get; private set; } = new();
    public RunRingConfigFile RunRing { get; private set; } = new();
    public NascentSoulConfigFile NascentSoul { get; private set; } = new();
    public XianYuanConfigFile XianYuan { get; private set; } = new();
    public GuildConfigFile Guild { get; private set; } = new();
    public DailyTasksConfigFile DailyTasks { get; private set; } = new();
    public LundaoConfigFile Lundao { get; private set; } = new();
    public ZhenwoTowerConfigFile ZhenwoTower { get; private set; } = new();
    public TreasuresConfigFile Treasures { get; private set; } = new();
    public KunlunConfigFile Kunlun { get; private set; } = new();
    public CodexConfigFile Codex { get; private set; } = new();
    public PetsConfigFile Pets { get; private set; } = new();
    public FishingConfigFile Fishing { get; private set; } = new();
    public ExpeditionConfigFile Expedition { get; private set; } = new();
    public ArenaConfigFile Arena { get; private set; } = new();
    public PartnerConfigFile Partner { get; private set; } = new();
    public HardDungeonsConfigFile HardDungeons { get; private set; } = new();
    public Rank3v3ConfigFile Rank3v3 { get; private set; } = new();
    public HeartMethodsConfigFile HeartMethods { get; private set; } = new();
    public CaveConfigFile Cave { get; private set; } = new();
    public SpiritVeinsConfigFile SpiritVeins { get; private set; } = new();
    public CaveGardenConfigFile CaveGarden { get; private set; } = new();
    public SpecializationConfigFile Specialization { get; private set; } = new();
    public ConstitutionConfigFile Constitution { get; private set; } = new();
    public SpiritRootsConfigFile SpiritRoots { get; private set; } = new();
    public DaoFruitsConfigFile DaoFruits { get; private set; } = new();
    public MentorshipConfigFile Mentorship { get; private set; } = new();
    public EquipmentRefineConfigFile EquipmentRefine { get; private set; } = new();
    public CooldownsConfigFile Cooldowns { get; private set; } = new();
    public NobilityConfigFile Nobility { get; private set; } = new();
    public ParadiseConfigFile Paradise { get; private set; } = new();
    public EndgameConfigFile Endgame { get; private set; } = new();

    public GameConfigStore(DataPaths paths) => _paths = paths;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        Realms = await LoadFileAsync<RealmsConfigFile>("realms.json", cancellationToken) ?? new();
        Maps = await LoadFileAsync<MapsConfigFile>("maps.json", cancellationToken) ?? new();
        ExpLevels = await LoadFileAsync<ExpLevelsConfigFile>("exp_levels.json", cancellationToken) ?? new();
        LifeSkills = await LoadFileAsync<LifeSkillsConfigFile>("life_skills.json", cancellationToken) ?? new();
        Mining = await LoadFileAsync<GatheringAreasFile>("mining_areas.json", cancellationToken) ?? new();
        Herbs = await LoadFileAsync<GatheringAreasFile>("herb_areas.json", cancellationToken) ?? new();
        Items = await LoadFileAsync<ItemsConfigFile>("items.json", cancellationToken) ?? new();
        Alchemy = await LoadFileAsync<AlchemyRecipesFile>("alchemy_recipes.json", cancellationToken) ?? new();
        Forge = await LoadFileAsync<ForgeRecipesFile>("forge_recipes.json", cancellationToken) ?? new();
        Dungeons = await LoadFileAsync<DungeonsConfigFile>("dungeons.json", cancellationToken) ?? new();
        RunRing = await LoadFileAsync<RunRingConfigFile>("run_ring.json", cancellationToken) ?? new();
        NascentSoul = await LoadFileAsync<NascentSoulConfigFile>("nascent_soul.json", cancellationToken) ?? new();
        XianYuan = await LoadFileAsync<XianYuanConfigFile>("xianyuan.json", cancellationToken) ?? new();
        Guild = await LoadFileAsync<GuildConfigFile>("guild.json", cancellationToken) ?? new();
        DailyTasks = await LoadFileAsync<DailyTasksConfigFile>("daily_tasks.json", cancellationToken) ?? new();
        Lundao = await LoadFileAsync<LundaoConfigFile>("lundao.json", cancellationToken) ?? new();
        ZhenwoTower = await LoadFileAsync<ZhenwoTowerConfigFile>("zhenwo_tower.json", cancellationToken) ?? new();
        Treasures = await LoadFileAsync<TreasuresConfigFile>("treasures.json", cancellationToken) ?? new();
        Kunlun = await LoadFileAsync<KunlunConfigFile>("kunlun.json", cancellationToken) ?? new();
        Codex = await LoadFileAsync<CodexConfigFile>("codex.json", cancellationToken) ?? new();
        Pets = await LoadFileAsync<PetsConfigFile>("pets.json", cancellationToken) ?? new();
        Fishing = await LoadFileAsync<FishingConfigFile>("fishing.json", cancellationToken) ?? new();
        Expedition = await LoadFileAsync<ExpeditionConfigFile>("expedition.json", cancellationToken) ?? new();
        Arena = await LoadFileAsync<ArenaConfigFile>("arena.json", cancellationToken) ?? new();
        Partner = await LoadFileAsync<PartnerConfigFile>("partner.json", cancellationToken) ?? new();
        HardDungeons = await LoadFileAsync<HardDungeonsConfigFile>("hard_dungeons.json", cancellationToken) ?? new();
        Rank3v3 = await LoadFileAsync<Rank3v3ConfigFile>("rank_3v3.json", cancellationToken) ?? new();
        HeartMethods = await LoadFileAsync<HeartMethodsConfigFile>("heart_methods.json", cancellationToken) ?? new();
        Cave = await LoadFileAsync<CaveConfigFile>("cave_config.json", cancellationToken) ?? new();
        SpiritVeins = await LoadFileAsync<SpiritVeinsConfigFile>("spirit_veins.json", cancellationToken) ?? new();
        CaveGarden = await LoadFileAsync<CaveGardenConfigFile>("cave_garden.json", cancellationToken) ?? new();
        Specialization = await LoadFileAsync<SpecializationConfigFile>("specialization.json", cancellationToken) ?? new();
        Constitution = await LoadFileAsync<ConstitutionConfigFile>("constitution.json", cancellationToken) ?? new();
        SpiritRoots = await LoadFileAsync<SpiritRootsConfigFile>("spirit_roots.json", cancellationToken) ?? new();
        DaoFruits = await LoadFileAsync<DaoFruitsConfigFile>("dao_fruits.json", cancellationToken) ?? new();
        Mentorship = await LoadFileAsync<MentorshipConfigFile>("mentorship.json", cancellationToken) ?? new();
        EquipmentRefine = await LoadFileAsync<EquipmentRefineConfigFile>("equipment_refine.json", cancellationToken) ?? new();
        Cooldowns = await LoadFileAsync<CooldownsConfigFile>("cooldowns.json", cancellationToken) ?? new();
        Nobility = await LoadFileAsync<NobilityConfigFile>("nobility.json", cancellationToken) ?? new();
        Paradise = await LoadFileAsync<ParadiseConfigFile>("paradise.json", cancellationToken) ?? new();
        Endgame = await LoadFileAsync<EndgameConfigFile>("endgame.json", cancellationToken) ?? new();
    }

    public ItemDef? GetItem(string key) => Items.Items.FirstOrDefault(i => i.Key == key);

    public string GetItemName(string key) => GetItem(key)?.Name ?? key;

    public string GetRealmName(int level)
    {
        foreach (var r in Realms.Realms)
        {
            if (level >= r.MinLevel && level <= r.MaxLevel)
                return r.Name;
        }
        return "凡人";
    }

    public long GetExpToNext(int level)
    {
        var anchors = ExpLevels.Anchors.OrderBy(a => a.Level).ToList();
        if (anchors.Count == 0) return 1000L * level;

        if (level <= anchors[0].Level) return anchors[0].ExpToNext;
        if (level >= anchors[^1].Level) return anchors[^1].ExpToNext;

        for (var i = 0; i < anchors.Count - 1; i++)
        {
            var a = anchors[i];
            var b = anchors[i + 1];
            if (level >= a.Level && level < b.Level)
            {
                var t = (double)(level - a.Level) / (b.Level - a.Level);
                return (long)(a.ExpToNext + t * (b.ExpToNext - a.ExpToNext));
            }
        }

        return anchors[^1].ExpToNext;
    }

    private async Task<T?> LoadFileAsync<T>(string fileName, CancellationToken cancellationToken)
    {
        var path = Path.Combine(_paths.GameConfigDir, fileName);
        if (!File.Exists(path)) return default;
        await using var fs = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<T>(fs, _json, cancellationToken);
    }
}
