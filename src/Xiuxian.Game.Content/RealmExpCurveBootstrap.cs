using Xiuxian.Game.Content.Models;

namespace Xiuxian.Game.Content;

public static class RealmExpCurveBootstrap
{
    public static void EnsureAnchors(RealmExpCurveConfigFile curve)
    {
        // Shipped realm_exp_curve.json carries full per-level anchors; do not overwrite.
        if (curve.Anchors.Count > 0)
            return;

        var anchors = new List<ExpAnchor>();
        for (var lv = 1; lv <= 210; lv += 10)
        {
            var t = (lv - 1) / 209.0;
            var exp = (long)(110 + t * (149_999_999 - 110));
            anchors.Add(new ExpAnchor { Level = lv, ExpToNext = exp });
        }

        AddFixed(anchors, 211, 150_000_000);
        AddFixed(anchors, 251, 200_000_000);
        AddFixed(anchors, 281, 250_000_000);
        AddFixed(anchors, 331, 350_000_000);
        AddFixed(anchors, 361, 500_000_000);

        curve.Anchors = anchors.OrderBy(a => a.Level).ToList();
    }

    private static void AddFixed(List<ExpAnchor> anchors, int level, long exp)
    {
        if (anchors.All(a => a.Level != level))
            anchors.Add(new ExpAnchor { Level = level, ExpToNext = exp });
    }
}
