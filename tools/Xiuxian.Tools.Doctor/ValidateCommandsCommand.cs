using System.Text.RegularExpressions;

namespace Xiuxian.Tools.Doctor;

internal sealed class ValidateCommandsCommand : IDoctorCommand
{
    public Task<int> ExecuteAsync(DoctorContext context, string[] args, CancellationToken ct)
    {
        var report = new DoctorReport("validate-commands");
        var commandsRoot = Path.Combine(context.SrcRoot, "Xiuxian.Game.Commands");
        var registrationsFile = Path.Combine(commandsRoot, "Modules", "CommandRegistrationModules.cs");
        if (!File.Exists(registrationsFile))
        {
            report.AddError("registration-file", registrationsFile, "missing service registration file.");
            return Task.FromResult(report.PrintToConsole());
        }

        var registrationText = File.ReadAllText(registrationsFile);
        var registered = Regex.Matches(registrationText, @"Register<([A-Za-z_]\w+)>")
            .Cast<Match>()
            .Select(m => m.Groups[1].Value)
            .ToList();
        var duplicateRegistered = registered.GroupBy(x => x).Where(g => g.Count() > 1).ToList();
        foreach (var d in duplicateRegistered)
            report.AddError("duplicate-registration", d.Key, $"registered {d.Count()} times.");

        var handlers = DoctorFs.EnumerateFiles(commandsRoot, "*.cs")
            .Where(f => !f.Contains(@"\obj\") && !f.Contains(@"\bin\"))
            .SelectMany(f =>
            {
                var text = File.ReadAllText(f);
                return Regex.Matches(text, @"public\s+(?:sealed\s+|partial\s+)?class\s+([A-Za-z_]\w+Handler)\b")
                    .Cast<Match>()
                    .Select(m => m.Groups[1].Value);
            })
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var ignorePath = Path.Combine(context.RepoRoot, "tools", "Xiuxian.Tools.Doctor", "command-ignore.txt");
        var (ignore, ignoreErrors) = LoadIgnoreList(ignorePath);
        foreach (var err in ignoreErrors)
            report.AddError("ignore-invalid", ignorePath, err);
        var notRegistered = handlers.Where(h => !registered.Contains(h, StringComparer.Ordinal) && !ignore.Contains(h)).ToList();
        foreach (var h in notRegistered)
            report.AddError("handler-not-registered", h, "handler class exists but not registered.");

        var nameToType = new Dictionary<string, string>(StringComparer.Ordinal);
        var aliasToType = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var file in DoctorFs.EnumerateFiles(commandsRoot, "*.cs"))
        {
            var text = File.ReadAllText(file);
            var cls = Regex.Match(text, @"class\s+([A-Za-z_]\w+Handler)\b").Groups[1].Value;
            if (string.IsNullOrWhiteSpace(cls)) continue;
            var name = Regex.Match(text, @"public\s+string\s+Name\s*=>\s*""([^""]+)""").Groups[1].Value;
            if (!string.IsNullOrWhiteSpace(name))
            {
                if (nameToType.TryGetValue(name, out var exists) && !string.Equals(exists, cls, StringComparison.Ordinal))
                    report.AddError("command-name-conflict", name, $"{exists} and {cls}");
                else
                    nameToType[name] = cls;
            }

            foreach (Match alias in Regex.Matches(text, @"Aliases\s*=>\s*new\[\]\s*\{([^\}]*)\}", RegexOptions.Singleline))
            {
                foreach (Match quoted in Regex.Matches(alias.Groups[1].Value, @"""([^""]+)"""))
                {
                    var value = quoted.Groups[1].Value.Trim();
                    if (string.IsNullOrWhiteSpace(value)) continue;
                    if (aliasToType.TryGetValue(value, out var existsAlias) && !string.Equals(existsAlias, cls, StringComparison.Ordinal))
                        report.AddError("command-alias-conflict", value, $"{existsAlias} and {cls}");
                    else
                        aliasToType[value] = cls;
                }
            }
        }

        ValidateCommandsJsonConsistency(context, report, registered.Distinct(StringComparer.Ordinal).Count());

        return Task.FromResult(report.PrintToConsole());
    }

    private static (HashSet<string> IgnoreHandlers, List<string> Errors) LoadIgnoreList(string path)
    {
        var ignore = new HashSet<string>(StringComparer.Ordinal);
        var errors = new List<string>();
        if (!File.Exists(path)) return (ignore, errors);

        foreach (var line in File.ReadAllLines(path))
        {
            var trimmed = line.Trim();
            if (string.IsNullOrWhiteSpace(trimmed) || trimmed.StartsWith('#')) continue;
            var parts = trimmed.Split('|', 2, StringSplitOptions.TrimEntries);
            if (parts.Length != 2 || string.IsNullOrWhiteSpace(parts[1]))
            {
                errors.Add($"ignore entry must use `HandlerName|reason`: {trimmed}");
                continue;
            }

            ignore.Add(parts[0]);
        }

        return (ignore, errors);
    }

    private static void ValidateCommandsJsonConsistency(DoctorContext context, DoctorReport report, int commandCountByHandlers)
    {
        var jsonPath = Path.Combine(context.DataGameRoot, "commands.json");
        if (!File.Exists(jsonPath))
        {
            report.AddError("commands-json", jsonPath, "missing commands.json");
            return;
        }

        try
        {
            using var doc = DoctorFs.ParseJson(jsonPath);
            var commands = doc.RootElement.GetProperty("commands").EnumerateArray().ToList();
            if (commands.Count != commandCountByHandlers)
                report.AddError("commands-json-count-mismatch", jsonPath, $"json={commands.Count}, handlers={commandCountByHandlers}");
        }
        catch (Exception ex)
        {
            report.AddError("commands-json-parse", jsonPath, ex.Message);
        }
    }
}
