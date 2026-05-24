using System.Text.Json;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Mentorship;

internal sealed class MentorshipState
{
    public string? MasterWxId { get; set; }
    public List<string> DiscipleWxIds { get; set; } = [];
    public List<string> PendingApprenticeWxIds { get; set; } = [];
    public int Contribution { get; set; }
}

internal static class MentorshipStateHelper
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public static MentorshipState Load(PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.MentorshipJson) || p.MentorshipJson == "{}")
            return new MentorshipState();
        try { return JsonSerializer.Deserialize<MentorshipState>(p.MentorshipJson, JsonOpts) ?? new(); }
        catch { return new MentorshipState(); }
    }

    public static void Save(PlayerEntity p, MentorshipState s) =>
        p.MentorshipJson = JsonSerializer.Serialize(s, JsonOpts);
}
