using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Xiuxian.Tools.Doctor;

internal sealed class ValidateConfigCommand : IDoctorCommand
{
    public Task<int> ExecuteAsync(DoctorContext context, string[] args, CancellationToken ct)
    {
        var report = new DoctorReport("validate-config");
        var gameRoot = context.DataGameRoot;
        var jsonFiles = DoctorFs.EnumerateFiles(gameRoot, "*.json").ToList();
        var knownItemIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var file in jsonFiles)
        {
            try
            {
                using var doc = DoctorFs.ParseJson(file);
                CollectItemIds(doc.RootElement, knownItemIds);
                ValidateNode(doc.RootElement, file, report, "$");
                ValidateSchemaVersion(doc.RootElement, file, report);
                ValidateDraftStatus(doc.RootElement, file, report);
            }
            catch (Exception ex)
            {
                report.AddError("json-parse", file, ex.Message);
            }
        }

        foreach (var file in jsonFiles)
        {
            try
            {
                using var doc = DoctorFs.ParseJson(file);
                BattlefieldConfigValidation.ValidateActive(doc.RootElement, file, gameRoot, report, knownItemIds);
                RealmConfigValidation.ValidateActive(doc.RootElement, file, report, knownItemIds);
                Phase204ConfigValidation.Validate(doc.RootElement, file, gameRoot, report, knownItemIds);
                Phase22BConfigValidation.Validate(doc.RootElement, file, gameRoot, report);
                Phase22CConfigValidation.Validate(doc.RootElement, file, gameRoot, report);
                KunlunTrialConfigValidation.Validate(doc.RootElement, file, report, knownItemIds);
                ConquestConfigValidation.Validate(doc.RootElement, file, report, knownItemIds);
                RunRingConfigValidation.Validate(doc.RootElement, file, report);
                RunRingTaskQuotaConfigValidation.Validate(doc.RootElement, file, report, knownItemIds);
                RunRingBoxConfigValidation.Validate(doc.RootElement, file, report, knownItemIds);
                SpiritualRootConfigValidation.Validate(doc.RootElement, file, report);
                ValidateItemRefs(doc.RootElement, file, report, "$", knownItemIds);
                ValidateGenericRefs(doc.RootElement, file, report, "$", knownItemIds);
            }
            catch
            {
                // parse errors already reported
            }
        }

        Phase22CConfigValidation.ValidateGmCommandDoc(context.RepoRoot, report);
        return Task.FromResult(report.PrintToConsole());
    }

    private static void CollectItemIds(JsonElement node, HashSet<string> itemIds)
    {
        if (node.ValueKind == JsonValueKind.Object)
        {
            if (node.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String)
                itemIds.Add(id.GetString() ?? string.Empty);
            if (node.TryGetProperty("key", out var key) && key.ValueKind == JsonValueKind.String)
                itemIds.Add(key.GetString() ?? string.Empty);
            foreach (var p in node.EnumerateObject()) CollectItemIds(p.Value, itemIds);
        }
        else if (node.ValueKind == JsonValueKind.Array)
        {
            foreach (var v in node.EnumerateArray()) CollectItemIds(v, itemIds);
        }
    }

    private static void ValidateNode(JsonElement node, string file, DoctorReport report, string path)
    {
        if (node.ValueKind == JsonValueKind.Array)
        {
            var localIds = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var idx = 0;
            foreach (var item in node.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.Object)
                {
                    if (item.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String)
                    {
                        var value = id.GetString() ?? string.Empty;
                        if (localIds.TryGetValue(value, out var old))
                            report.AddError("duplicate-id", file, $"{path}[{old}] and [{idx}] share id={value}");
                        else
                            localIds[value] = idx;
                    }
                }

                ValidateNode(item, file, report, $"{path}[{idx}]");
                idx++;
            }
            return;
        }

        if (node.ValueKind != JsonValueKind.Object) return;
        foreach (var p in node.EnumerateObject())
        {
            var pName = p.Name.ToLowerInvariant();
            if ((pName.EndsWith("id") || pName.EndsWith("key")) &&
                p.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                report.AddError("required-field", file, $"{path}.{p.Name} is required");
            if ((pName.Contains("chance") || pName.Contains("rate") || pName.Contains("probability")) && p.Value.ValueKind == JsonValueKind.Number)
            {
                var val = p.Value.GetDouble();
                if (!(val >= 0 && val <= 100))
                    report.AddError("probability-range", file, $"{path}.{p.Name}={val} out of range [0,100]");
            }
            if (pName.Contains("weight") && p.Value.ValueKind == JsonValueKind.Number && p.Value.GetDouble() <= 0)
                report.AddError("weight-positive", file, $"{path}.{p.Name} must be > 0");
            if ((pName.Contains("hp") || pName.Contains("attack") || pName.Contains("defense") || pName.Contains("level")) && p.Value.ValueKind == JsonValueKind.Number && p.Value.GetDouble() < 0)
                report.AddError("numeric-nonnegative", file, $"{path}.{p.Name} must be >= 0");

            ValidateNode(p.Value, file, report, $"{path}.{p.Name}");
        }
    }

    private static void ValidateDraftStatus(JsonElement root, string file, DoctorReport report)
    {
        if (root.ValueKind != JsonValueKind.Object) return;
        if (!root.TryGetProperty("status", out var status) || status.ValueKind != JsonValueKind.String)
            return;
        if (!string.Equals(status.GetString(), "draft", StringComparison.OrdinalIgnoreCase))
            return;
        report.AddWarning(
            "config-draft",
            file,
            "status=draft: not loaded by GameConfigStore; not production truth until status=active and registered in GameConfigStore");
    }

    private static void ValidateSchemaVersion(JsonElement root, string file, DoctorReport report)
    {
        if (root.ValueKind != JsonValueKind.Object) return;
        if (!root.TryGetProperty("schemaVersion", out var schema)) return;
        if (schema.ValueKind != JsonValueKind.Number)
            report.AddError("schema-version", file, "schemaVersion must be numeric");
        else if (schema.GetInt32() <= 0)
            report.AddError("schema-version", file, "schemaVersion must be > 0");
    }

    private static void ValidateItemRefs(JsonElement node, string file, DoctorReport report, string path, HashSet<string> knownItemIds)
    {
        if (node.ValueKind == JsonValueKind.Object)
        {
            foreach (var p in node.EnumerateObject())
            {
                var name = p.Name.ToLowerInvariant();
                if ((name.EndsWith("itemid") || name.EndsWith("itemkey")) && p.Value.ValueKind == JsonValueKind.String)
                {
                    var val = p.Value.GetString();
                    if (!string.IsNullOrWhiteSpace(val) && !knownItemIds.Contains(val))
                        report.AddError("item-reference", file, $"{path}.{p.Name}={val} not found in known id/key set");
                }
                ValidateItemRefs(p.Value, file, report, $"{path}.{p.Name}", knownItemIds);
            }
        }
        else if (node.ValueKind == JsonValueKind.Array)
        {
            var index = 0;
            foreach (var it in node.EnumerateArray())
            {
                ValidateItemRefs(it, file, report, $"{path}[{index}]", knownItemIds);
                index++;
            }
        }
    }

    private static void ValidateGenericRefs(JsonElement node, string file, DoctorReport report, string path, HashSet<string> knownIds)
    {
        if (node.ValueKind == JsonValueKind.Object)
        {
            foreach (var p in node.EnumerateObject())
            {
                var name = p.Name.ToLowerInvariant();
                if ((name.EndsWith("id") || name.EndsWith("key")) && p.Value.ValueKind == JsonValueKind.String)
                {
                    var val = p.Value.GetString();
                    if (!string.IsNullOrWhiteSpace(val) &&
                        (name is "itemid" or "itemkey" or "monsterid" or "skillid" or "dungeonid" or "dropid") &&
                        !knownIds.Contains(val))
                    {
                        report.AddError("cross-reference", file, $"{path}.{p.Name}={val} not found");
                    }
                }

                ValidateGenericRefs(p.Value, file, report, $"{path}.{p.Name}", knownIds);
            }
        }
        else if (node.ValueKind == JsonValueKind.Array)
        {
            var i = 0;
            foreach (var it in node.EnumerateArray())
            {
                ValidateGenericRefs(it, file, report, $"{path}[{i}]", knownIds);
                i++;
            }
        }
    }
}

internal sealed class ValidateFilesCommand : IDoctorCommand
{
    public Task<int> ExecuteAsync(DoctorContext context, string[] args, CancellationToken ct)
    {
        var report = new DoctorReport("validate-files");
        var allFiles = DoctorFs.EnumerateFiles(context.RepoRoot, "*.*")
            .Where(f => !f.Contains(@"\.git\") && !f.Contains(@"\bin\") && !f.Contains(@"\obj\") && !f.Contains(@"\releases\"))
            .ToList();

        var byNormalized = allFiles.GroupBy(f => f.Replace('\\', '/').ToLowerInvariant());
        foreach (var g in byNormalized.Where(g => g.Count() > 1))
            report.AddError("normalized-duplicate-path", g.Key, string.Join(" | ", g));

        var backupRegex = new Regex(@"(\.copy|\.bak|backup|old)\.", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        foreach (var f in allFiles.Where(f => backupRegex.IsMatch(Path.GetFileName(f))))
            report.AddError("suspicious-backup-file", f, "possible backup file should be archived or ignored.");

        var classes = DoctorFs.ScanPublicClasses(context.SrcRoot).ToList();
        var dupPublicClassName = classes.GroupBy(x => x.ClassName, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1);
        foreach (var d in dupPublicClassName)
            report.AddError("duplicate-public-class", d.Key, string.Join(" | ", d.Select(x => x.Path)));
        var dupClass = classes.GroupBy(x => $"{x.Namespace}.{x.ClassName}", StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1);
        foreach (var d in dupClass)
            report.AddError("duplicate-namespace-class", d.Key, string.Join(" | ", d.Select(x => x.Path)));

        foreach (var csproj in DoctorFs.EnumerateFiles(context.RepoRoot, "*.csproj"))
        {
            try
            {
                var doc = XDocument.Load(csproj);
                var includes = doc.Descendants().Where(e => e.Name.LocalName == "Compile")
                    .Select(e => e.Attribute("Include")?.Value)
                    .Where(v => !string.IsNullOrWhiteSpace(v))
                    .ToList();
                var dupInclude = includes.GroupBy(x => x!, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1);
                foreach (var d in dupInclude)
                    report.AddError("csproj-duplicate-include", csproj, d.Key);
                foreach (var include in includes.Where(i => backupRegex.IsMatch(Path.GetFileName(i!))))
                    report.AddError("csproj-suspicious-include", csproj, include!);
            }
            catch (Exception ex)
            {
                report.AddError("csproj-parse", csproj, ex.Message);
            }
        }

        return Task.FromResult(report.PrintToConsole());
    }
}
