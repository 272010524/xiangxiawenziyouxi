using System.Text.Json;
using Xiuxian.Infrastructure.Paths;

namespace Xiuxian.Game.Core.Guild;

public sealed class HeavenlyCourtStateStore(DataPaths paths)
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };
    private readonly string _path = Path.Combine(paths.EphemeralRoot, "heavenly_court_war.json");
    private readonly object _lock = new();

    public HeavenlyCourtWarState Load()
    {
        lock (_lock)
        {
            if (!File.Exists(_path)) return new HeavenlyCourtWarState();
            try
            {
                var json = File.ReadAllText(_path);
                return JsonSerializer.Deserialize<HeavenlyCourtWarState>(json, JsonOpts) ?? new();
            }
            catch { return new HeavenlyCourtWarState(); }
        }
    }

    public void Save(HeavenlyCourtWarState state)
    {
        lock (_lock)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.WriteAllText(_path, JsonSerializer.Serialize(state, JsonOpts));
        }
    }
}

public sealed class HeavenlyCourtWarState
{
    public string WeekKey { get; set; } = "";
    public List<long> RegisteredGuildIds { get; set; } = [];
    public bool BattleOpen { get; set; }
    public DateTimeOffset? BattleStartedAt { get; set; }
    public DateTimeOffset? BattleEndsAt { get; set; }
    public int CurrentBossIndex { get; set; }
    public long BossHpRemaining { get; set; }
    public Dictionary<long, long> GuildDamage { get; set; } = new();
    public Dictionary<string, long> PlayerDamage { get; set; } = new();
    public Dictionary<string, long> PlayerDeathUntilUnix { get; set; } = new();
    public List<int> DefeatedBossIndices { get; set; } = [];
    public long? OccupyingGuildId { get; set; }
    public DateTimeOffset? OccupyingUntil { get; set; }
    public string? LastWinnerGuildName { get; set; }
    public DateTimeOffset? LastResetAt { get; set; }
}
