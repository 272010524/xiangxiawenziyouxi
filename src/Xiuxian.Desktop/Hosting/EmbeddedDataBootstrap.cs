using System.Reflection;
using System.IO;
using Xiuxian.Infrastructure.Paths;

namespace Xiuxian.Desktop.Hosting;

/// <summary>
/// Materialize default data templates embedded into the single-file exe.
/// Only creates missing files/directories; never overwrites existing runtime data.
/// </summary>
public static class EmbeddedDataBootstrap
{
    private const string Prefix = "Xiuxian.DefaultData.";

    public static void EnsureDefaultData(DataPaths paths)
    {
        paths.EnsureCreated();

        var asm = Assembly.GetExecutingAssembly();
        var names = asm.GetManifestResourceNames();

        // appsettings.json (template)
        CopyIfMissing(
            asm,
            $"{Prefix}assets.config.appsettings.json",
            paths.ConfigFile);

        // game/*.json (required configs)
        foreach (var name in names)
        {
            if (!name.StartsWith($"{Prefix}assets.game.", StringComparison.Ordinal))
                continue;

            var relative = name.Substring($"{Prefix}assets.game.".Length);
            if (!relative.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                continue;

            // We embed flat game/*.json so logical name suffix is the file name.
            var fileName = relative;
            if (string.IsNullOrWhiteSpace(fileName))
                continue;

            var dst = Path.Combine(paths.GameConfigDir, fileName);
            CopyIfMissing(asm, name, dst);
        }
    }

    private static void CopyIfMissing(Assembly asm, string resourceName, string dstPath)
    {
        if (File.Exists(dstPath))
            return;

        Directory.CreateDirectory(Path.GetDirectoryName(dstPath)!);
        using var stream = asm.GetManifestResourceStream(resourceName);
        if (stream is null)
            return;

        using var fs = File.Open(dstPath, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        stream.CopyTo(fs);
    }
}

