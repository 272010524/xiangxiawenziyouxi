namespace Xiuxian.Game.Core.World;

public sealed class WorldBossStateStore
{
    private readonly object _lock = new();
    public WorldBossRuntime? Current { get; private set; }

    public void Set(WorldBossRuntime runtime)
    {
        lock (_lock) { Current = runtime; }
    }

    public WorldBossRuntime? Get()
    {
        lock (_lock) { return Current; }
    }
}

public sealed class WorldBossRuntime
{
    public int BossId { get; set; }
    public string Name { get; set; } = "";
    public string Flavor { get; set; } = "";
    public long MaxHp { get; set; }
    public long Hp { get; set; }
    public DateTimeOffset SpawnedAt { get; set; }
    public string? LastHitWxId { get; set; }
    public string? LastHitNick { get; set; }
}
