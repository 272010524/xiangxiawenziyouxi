using System.Text.Json;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.RunRing;

internal static class RunRingExploreBaseline
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public static long ReadExploresToday(PlayerEntity p)
    {
        if (!string.IsNullOrWhiteSpace(p.NascentSoulJson))
        {
            try
            {
                var s = JsonSerializer.Deserialize<NascentExploreSnapshot>(p.NascentSoulJson, JsonOpts);
                if (s is not null) return s.ExploresToday;
            }
            catch { /* fall through */ }
        }
        return p.ExploreCountToday;
    }

    private sealed class NascentExploreSnapshot
    {
        public long ExploresToday { get; set; }
    }
}
