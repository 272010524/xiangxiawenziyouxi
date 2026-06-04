using System.Collections.Concurrent;

namespace Xiuxian.Game.Core.NascentSoul;

public sealed class NascentRelicMatchStore
{
    private long _nextId = 21_000;
    private readonly ConcurrentDictionary<long, NascentRelicRoom> _rooms = new();

    public long CreateRoom(int mapId, int mapLevel)
    {
        var id = Interlocked.Increment(ref _nextId);
        var room = new NascentRelicRoom
        {
            Id = id,
            MapId = mapId,
            MapLevel = mapLevel,
            CreatedAt = DateTimeOffset.UtcNow,
            OpenAt = DateTimeOffset.UtcNow.AddMinutes(15),
        };
        _rooms[id] = room;
        return id;
    }

    public NascentRelicRoom? Get(long id) => _rooms.TryGetValue(id, out var r) ? r : null;

    public IReadOnlyList<NascentRelicRoom> ListOpen(int? levelFilter = null)
    {
        var now = DateTimeOffset.UtcNow;
        return _rooms.Values
            .Where(r => r.Status == NascentRelicRoomStatus.Waiting && r.OpenAt > now)
            .Where(r => levelFilter is null || r.MapLevel == levelFilter)
            .OrderByDescending(r => r.Id)
            .Take(20)
            .ToList();
    }

    public bool TrySignup(NascentRelicRoom room, string wxId, string displayName)
    {
        lock (room)
        {
            if (room.Status != NascentRelicRoomStatus.Waiting) return false;
            if (room.Players.Any(p => p.WxId == wxId)) return true;
            if (room.Players.Count >= 8) return false;
            room.Players.Add(new NascentRelicPlayer { WxId = wxId, DisplayName = displayName });
            if (room.Players.Count >= 8)
                room.OpenAt = DateTimeOffset.UtcNow;
            return true;
        }
    }

    public void FinishRoom(NascentRelicRoom room)
    {
        lock (room) room.Status = NascentRelicRoomStatus.Finished;
    }

    public void Remove(long id) => _rooms.TryRemove(id, out _);
}

public enum NascentRelicRoomStatus
{
    Waiting,
    Fighting,
    Finished,
}

public sealed class NascentRelicRoom
{
    public long Id { get; set; }
    public int MapId { get; set; }
    public int MapLevel { get; set; }
    public NascentRelicRoomStatus Status { get; set; } = NascentRelicRoomStatus.Waiting;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset OpenAt { get; set; }
    public List<NascentRelicPlayer> Players { get; set; } = [];
    public List<NascentRelicBattleResult> Results { get; set; } = [];
}

public sealed class NascentRelicPlayer
{
    public string WxId { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public int Rank { get; set; }
}

public sealed class NascentRelicBattleResult
{
    public string WinnerWxId { get; set; } = "";
    public string LoserWxId { get; set; } = "";
}
