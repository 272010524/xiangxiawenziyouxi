using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Team;

internal static class TeamHelper
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public static List<string> ParseMembers(PartyEntity party)
    {
        try { return JsonSerializer.Deserialize<List<string>>(party.MembersJson, JsonOpts) ?? []; }
        catch { return []; }
    }

    public static void SaveMembers(PartyEntity party, List<string> members) =>
        party.MembersJson = JsonSerializer.Serialize(members.Distinct().ToList(), JsonOpts);

    public static async Task<long> GetTeamCombatPowerAsync(
        XiuxianDbContext db, GameConfigStore config, PartyEntity party, CancellationToken ct)
    {
        var members = ParseMembers(party);
        long total = 0;
        foreach (var wx in members)
        {
            var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wx, ct);
            if (p is null) continue;
            total += AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config).CombatPower;
        }
        var count = Math.Max(1, members.Count);
        return (long)(total * (0.6 + 0.15 * count));
    }
}
