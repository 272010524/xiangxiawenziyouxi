using System.Text.Json;
using Xiuxian.Infrastructure.Paths;

namespace Xiuxian.Game.Core.Guild;

public sealed class GuildWarStateStore(DataPaths paths)
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };
    private readonly string _path = Path.Combine(paths.EphemeralRoot, "guild_war_season.json");
    private readonly object _lock = new();

    public GuildWarSeasonState Load()
    {
        lock (_lock)
        {
            if (!File.Exists(_path)) return new GuildWarSeasonState();
            try
            {
                var json = File.ReadAllText(_path);
                return JsonSerializer.Deserialize<GuildWarSeasonState>(json, JsonOpts) ?? new();
            }
            catch { return new GuildWarSeasonState(); }
        }
    }

    public void Save(GuildWarSeasonState state)
    {
        lock (_lock)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.WriteAllText(_path, JsonSerializer.Serialize(state, JsonOpts));
        }
    }
}

public sealed class GuildWarSeasonState
{
    public string SeasonKey { get; set; } = "";
    public List<long> RegisteredGuildIds { get; set; } = [];
    public Dictionary<long, int> GuildPoints { get; set; } = new();
    public List<GuildWarBattleRecord> Battles { get; set; } = [];
    public DateTimeOffset? LastTickAt { get; set; }
}

public sealed class GuildWarBattleRecord
{
    public long GuildA { get; set; }
    public long GuildB { get; set; }
    public long WinnerGuildId { get; set; }
    public DateTimeOffset At { get; set; }
}
