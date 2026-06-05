using System.Text.Json;
using Xiuxian.Infrastructure.Paths;

namespace Xiuxian.Infrastructure.Bot;

/// <summary>机器人运行配置：绑定多个群聊后处理游戏指令，数据互通。</summary>
public sealed class BotSettingsStore(DataPaths paths)
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true, WriteIndented = true };

    private readonly string _file = Path.Combine(paths.AssetsRoot, "config", "bot_settings.json");
    private readonly string _backupFile = Path.Combine(paths.AssetsRoot, "config", "bot_settings.bak.json");

    private readonly object _lock = new();
    private BotSettingsData _data = new();

    public string SettingsFilePath => _file;

    /// <summary>兼容旧代码：返回第一个绑定群 ID。</summary>
    public string? BoundChatRoomId
    {
        get
        {
            lock (_lock)
                return _data.BoundChatRooms.FirstOrDefault()?.Id;
        }
    }

    public event Action? Changed;

    public void Load()
    {
        var loaded = TryLoadFile(_file);
        if (loaded is null && File.Exists(_backupFile))
            loaded = TryLoadFile(_backupFile);

        if (loaded is null) return;

        MigrateLegacySingleBinding(loaded);
        lock (_lock)
        {
            _data = loaded;
            if (_data.BoundChatRooms.Count == 0)
                TryMergeBoundFromBackupLocked();
        }
    }

    private BotSettingsData? TryLoadFile(string path)
    {
        if (!File.Exists(path)) return null;
        try
        {
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<BotSettingsData>(json, JsonOpts);
        }
        catch
        {
            return null;
        }
    }

    private void TryMergeBoundFromBackupLocked()
    {
        if (!File.Exists(_backupFile)) return;
        try
        {
            var json = File.ReadAllText(_backupFile);
            var bak = JsonSerializer.Deserialize<BotSettingsData>(json, JsonOpts);
            if (bak?.BoundChatRooms is not { Count: > 0 }) return;

            foreach (var g in bak.BoundChatRooms)
            {
                if (_data.BoundChatRooms.Any(b =>
                        string.Equals(b.Id, g.Id, StringComparison.OrdinalIgnoreCase)))
                    continue;
                _data.BoundChatRooms.Add(new BoundChatRoom { Id = g.Id, Name = g.Name });
            }
        }
        catch
        {
            // ignore
        }
    }

    private static void MigrateLegacySingleBinding(BotSettingsData d)
    {
        if (string.IsNullOrEmpty(d.BoundChatRoomId)) return;
        if (d.BoundChatRooms.Any(b =>
                string.Equals(b.Id, d.BoundChatRoomId, StringComparison.OrdinalIgnoreCase)))
            return;

        d.BoundChatRooms.Insert(0, new BoundChatRoom
        {
            Id = d.BoundChatRoomId,
            Name = d.BoundChatRoomDisplayName ?? d.BoundChatRoomId
        });
    }

    public void BindGroup(string chatRoomId, string? displayName = null)
    {
        if (string.IsNullOrWhiteSpace(chatRoomId))
            throw new ArgumentException("群 ID 不能为空");
        chatRoomId = NormalizeChatRoomId(chatRoomId);
        var name = displayName ?? chatRoomId;

        lock (_lock)
        {
            var existing = _data.BoundChatRooms.FirstOrDefault(b =>
                string.Equals(b.Id, chatRoomId, StringComparison.OrdinalIgnoreCase));
            if (existing is not null)
                existing.Name = name;
            else
                _data.BoundChatRooms.Add(new BoundChatRoom { Id = chatRoomId, Name = name });

            NoteRecentChatRoomLocked(chatRoomId, name);
        }

        Save();
        Changed?.Invoke();
    }

    public void UnbindGroup(string chatRoomId)
    {
        if (string.IsNullOrWhiteSpace(chatRoomId)) return;
        chatRoomId = NormalizeChatRoomId(chatRoomId);

        lock (_lock)
        {
            _data.BoundChatRooms.RemoveAll(b =>
                string.Equals(b.Id, chatRoomId, StringComparison.OrdinalIgnoreCase));
        }

        Save();
        Changed?.Invoke();
    }

    public void UnbindAll()
    {
        lock (_lock) _data.BoundChatRooms.Clear();
        Save();
        Changed?.Invoke();
    }

    /// <summary>将已绑定的旧群替换为新群（封群迁移），玩家 SQLite 数据不变。</summary>
    public (bool Ok, string Message) ReplaceBoundGroup(string oldChatRoomId, string newChatRoomId, string? newDisplayName = null)
    {
        if (string.IsNullOrWhiteSpace(oldChatRoomId))
            return (false, "请填写原群 ID");
        if (string.IsNullOrWhiteSpace(newChatRoomId))
            return (false, "请填写新群 ID");

        oldChatRoomId = NormalizeChatRoomId(oldChatRoomId);
        newChatRoomId = NormalizeChatRoomId(newChatRoomId);

        if (string.Equals(oldChatRoomId, newChatRoomId, StringComparison.OrdinalIgnoreCase))
            return (false, "原群与新群相同");

        lock (_lock)
        {
            var idx = _data.BoundChatRooms.FindIndex(b =>
                string.Equals(b.Id, oldChatRoomId, StringComparison.OrdinalIgnoreCase));

            if (idx < 0)
            {
                var addName = newDisplayName ?? newChatRoomId;
                _data.BoundChatRooms.Add(new BoundChatRoom { Id = newChatRoomId, Name = addName });
                NoteRecentChatRoomLocked(newChatRoomId, addName);
                Save();
                Changed?.Invoke();
                return (true, $"原群未在绑定列表，已直接绑定新群：{newChatRoomId}");
            }

            var old = _data.BoundChatRooms[idx];
            var name = string.IsNullOrWhiteSpace(newDisplayName)
                ? $"{old.Name}（迁自 {ShortId(oldChatRoomId)}）"
                : newDisplayName.Trim();

            _data.BoundChatRooms[idx] = new BoundChatRoom { Id = newChatRoomId, Name = name };
            for (var i = _data.BoundChatRooms.Count - 1; i >= 0; i--)
            {
                if (i != idx && string.Equals(_data.BoundChatRooms[i].Id, newChatRoomId, StringComparison.OrdinalIgnoreCase))
                    _data.BoundChatRooms.RemoveAt(i);
            }

            NoteRecentChatRoomLocked(newChatRoomId, name);
            NoteRecentChatRoomLocked(oldChatRoomId, old.Name);
        }

        Save();
        Changed?.Invoke();
        return (true, $"已从 {oldChatRoomId} 切换到 {newChatRoomId}。所有玩家数据保持互通，在新群发指令即可。");
    }

    private static string ShortId(string id) =>
        id.Length > 12 ? id[..8] + "…" : id;

    public bool IsGameChatAllowed(string chatId, bool isGroup)
    {
        if (!isGroup) return true;
        lock (_lock)
        {
            // Backward-compatible fallback: if no group is bound yet, allow group commands.
            if (_data.BoundChatRooms.Count == 0)
                return true;

            return _data.BoundChatRooms.Any(b =>
                string.Equals(b.Id, chatId, StringComparison.OrdinalIgnoreCase));
        }
    }

    /// <summary>群是否在游戏绑定列表中；未配置任何绑定群时恒为 false。</summary>
    public bool IsChatRoomBound(string chatId)
    {
        if (string.IsNullOrWhiteSpace(chatId) ||
            !chatId.EndsWith("@chatroom", StringComparison.OrdinalIgnoreCase))
            return false;

        lock (_lock)
        {
            if (_data.BoundChatRooms.Count == 0)
                return false;

            return _data.BoundChatRooms.Any(b =>
                string.Equals(b.Id, chatId, StringComparison.OrdinalIgnoreCase));
        }
    }

    public void NoteSeenChatRoom(string chatRoomId, string? displayName)
    {
        if (!chatRoomId.EndsWith("@chatroom", StringComparison.OrdinalIgnoreCase)) return;
        bool changed;
        lock (_lock) changed = NoteSeenChatRoomLocked(chatRoomId, displayName ?? chatRoomId);
        if (!changed)
            return;

        Save();
        Changed?.Invoke();
    }

    public IReadOnlyList<BoundChatRoom> GetBoundChatRooms()
    {
        lock (_lock) return _data.BoundChatRooms.ToList();
    }

    public IReadOnlyList<RecentChatRoom> GetRecentChatRooms()
    {
        lock (_lock) return _data.RecentChatRooms.ToList();
    }

    /// <summary>从 Hook 通讯录导入群（合并到最近群列表，不覆盖已有绑定）。</summary>
    public void ImportChatRooms(IReadOnlyList<(string Id, string Name)> rooms)
    {
        lock (_lock)
        {
            foreach (var (id, name) in rooms)
            {
                if (string.IsNullOrWhiteSpace(id) || !id.Contains("@chatroom", StringComparison.OrdinalIgnoreCase))
                    continue;
                var norm = NormalizeChatRoomId(id);
                var display = string.IsNullOrWhiteSpace(name) ? norm : name.Trim();
                NoteRecentChatRoomLocked(norm, display);
            }
        }

        Save();
        Changed?.Invoke();
    }

    private void NoteRecentChatRoomLocked(string chatRoomId, string displayName)
    {
        _data.RecentChatRooms.RemoveAll(r => r.Id == chatRoomId);
        _data.RecentChatRooms.Insert(0, new RecentChatRoom { Id = chatRoomId, Name = displayName });
        _data.RecentChatRooms = _data.RecentChatRooms.Take(50).ToList();
    }

    private bool NoteSeenChatRoomLocked(string chatRoomId, string displayName)
    {
        var existing = _data.RecentChatRooms.FirstOrDefault(r =>
            string.Equals(r.Id, chatRoomId, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            var name = string.IsNullOrWhiteSpace(displayName) ? chatRoomId : displayName.Trim();
            if (existing.Name == name)
                return false;

            existing.Name = name;
            return true;
        }

        NoteRecentChatRoomLocked(chatRoomId, displayName);
        return true;
    }

    private static string NormalizeChatRoomId(string chatRoomId)
    {
        chatRoomId = chatRoomId.Trim();
        if (!chatRoomId.EndsWith("@chatroom", StringComparison.OrdinalIgnoreCase))
            chatRoomId += "@chatroom";
        return chatRoomId;
    }

    private void Save()
    {
        var dir = Path.GetDirectoryName(_file)!;
        Directory.CreateDirectory(dir);
        BotSettingsData snapshot;
        lock (_lock)
        {
            snapshot = new BotSettingsData
            {
                BoundChatRooms = _data.BoundChatRooms.ToList(),
                RecentChatRooms = _data.RecentChatRooms.ToList()
            };
        }

        var json = JsonSerializer.Serialize(snapshot, JsonOpts);
        var temp = _file + ".tmp";
        File.WriteAllText(temp, json, System.Text.Encoding.UTF8);
        if (File.Exists(_file))
            File.Copy(_file, _backupFile, overwrite: true);
        File.Move(temp, _file, overwrite: true);
    }

    private sealed class BotSettingsData
    {
        public string? BoundChatRoomId { get; set; }
        public string? BoundChatRoomDisplayName { get; set; }
        public List<BoundChatRoom> BoundChatRooms { get; set; } = [];
        public List<RecentChatRoom> RecentChatRooms { get; set; } = [];
    }

    public sealed class BoundChatRoom
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
    }

    public sealed class RecentChatRoom
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
    }
}
