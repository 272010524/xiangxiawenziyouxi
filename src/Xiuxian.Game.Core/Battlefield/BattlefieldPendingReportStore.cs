using System.Text.Json;
using Xiuxian.Infrastructure.Paths;

namespace Xiuxian.Game.Core.Battlefield;

public sealed class BattlefieldPendingReportStore(DataPaths paths)
{
    private const string FileName = "battlefield_pending_reports.json";
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };
    private readonly object _lock = new();

    public BattlefieldPendingReportFile Load()
    {
        lock (_lock)
        {
            if (!PathGuard.TryResolveUnder(paths.EphemeralRoot, FileName, out var fullPath, out _))
                return new();
            if (!File.Exists(fullPath)) return new();
            try
            {
                return JsonSerializer.Deserialize<BattlefieldPendingReportFile>(
                           File.ReadAllText(fullPath), JsonOpts) ?? new();
            }
            catch
            {
                return new();
            }
        }
    }

    public void Save(BattlefieldPendingReportFile file)
    {
        lock (_lock)
        {
            if (!PathGuard.TryResolveUnder(paths.EphemeralRoot, FileName, out var fullPath, out _))
                return;
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
            File.WriteAllText(fullPath, JsonSerializer.Serialize(file, JsonOpts));
        }
    }
}
