using System.Text.Json;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Mentorship;

internal sealed class MentorshipState
{
    public int SchemaVersion { get; set; } = 2;
    public string? MasterWxId { get; set; }
    public List<string> DiscipleWxIds { get; set; } = [];
    public List<string> PendingApprenticeWxIds { get; set; } = [];
    public int Contribution { get; set; }
    public Dictionary<string, int> LifetimeTeachCounts { get; set; } = new();
    public string LastMasterChangeDay { get; set; } = "";
}

internal static class MentorshipStateHelper
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public static MentorshipState Load(PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.MentorshipJson) || p.MentorshipJson == "{}")
            return new MentorshipState();
        try
        {
            var state = JsonSerializer.Deserialize<MentorshipState>(p.MentorshipJson, JsonOpts) ?? new();
            state.SchemaVersion = Math.Max(state.SchemaVersion, 2);
            return state;
        }
        catch { return new MentorshipState(); }
    }

    public static void Save(PlayerEntity p, MentorshipState s) =>
        p.MentorshipJson = JsonSerializer.Serialize(s, JsonOpts);
}
