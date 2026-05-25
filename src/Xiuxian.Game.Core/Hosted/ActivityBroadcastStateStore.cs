using System.Text.Json;
using Xiuxian.Infrastructure.Paths;

namespace Xiuxian.Game.Core.Hosted;

public sealed class ActivityBroadcastStateStore(DataPaths paths)
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };
    private readonly string _path = Path.Combine(paths.EphemeralRoot, "activity_broadcast_state.json");
    private readonly object _lock = new();

    public ActivityBroadcastState Load()
    {
        lock (_lock)
        {
            if (!File.Exists(_path)) return new();
            try
            {
                return JsonSerializer.Deserialize<ActivityBroadcastState>(File.ReadAllText(_path), JsonOpts) ?? new();
            }
            catch
            {
                return new();
            }
        }
    }

    public void Save(ActivityBroadcastState state)
    {
        lock (_lock)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.WriteAllText(_path, JsonSerializer.Serialize(state, JsonOpts));
        }
    }
}

public sealed class ActivityBroadcastState
{
    public Dictionary<string, string> LastFiredDateByKey { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, DateTimeOffset> LastTickUtcByKind { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}
