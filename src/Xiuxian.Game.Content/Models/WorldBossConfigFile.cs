namespace Xiuxian.Game.Content.Models;

public sealed class WorldBossConfigFile
{
    public int SpawnIntervalMinutes { get; set; } = 180;
    public int AttackCooldownSeconds { get; set; } = 300;
    public List<WorldBossDef> Bosses { get; set; } = [];
    public WorldBossRewardsDef Rewards { get; set; } = new();
}

public sealed class WorldBossDef
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public long Hp { get; set; }
    public string Flavor { get; set; } = "";
}

public sealed class WorldBossRewardsDef
{
    public int StonesPerMillionDamage { get; set; } = 500;
    public long CultPerKill { get; set; } = 50000;
    public long StonesPerKill { get; set; } = 20000;
}
