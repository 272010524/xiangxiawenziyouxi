using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Xiuxian.Tools.Doctor;

internal sealed class CheckCommand : IDoctorCommand
{
    public async Task<int> ExecuteAsync(DoctorContext context, string[] args, CancellationToken ct)
    {
        var started = DateTimeOffset.UtcNow;
        var commands = new ValidateCommandsCommand();
        var config = new ValidateConfigCommand();
        var files = new ValidateFilesCommand();
        var stats = new StatsCommand();

        var c1 = await commands.ExecuteAsync(context, args, ct);
        var c2 = await config.ExecuteAsync(context, args, ct);
        var c3 = await files.ExecuteAsync(context, args, ct);
        var c4 = await stats.ExecuteAsync(context, ["--check"], ct);

        var light = new DoctorReport("lightweight-checks");
        if (!File.Exists(context.SolutionFile))
            light.AddError("solution", context.SolutionFile, "missing solution file.");
        if (!Directory.Exists(context.TestsRoot))
            light.AddError("tests", context.TestsRoot, "tests folder missing.");
        light.PrintToConsole();
        var c5 = light.HasErrors ? 1 : 0;

        var exitCode = (c1 | c2 | c3 | c4 | c5) == 0 ? 0 : 1;
        var failedChecks = new List<string>();
        if (c1 != 0) failedChecks.Add("validate-commands");
        if (c2 != 0) failedChecks.Add("validate-config");
        if (c3 != 0) failedChecks.Add("validate-files");
        if (c4 != 0) failedChecks.Add("stats --check");
        if (c5 != 0) failedChecks.Add("lightweight-checks");

        var write = DoctorRunStatusStore.TryWrite(
            context,
            new DoctorRunStatus(
                DateTimeOffset.UtcNow,
                exitCode == 0 ? "passed" : "failed",
                exitCode,
                (long)(DateTimeOffset.UtcNow - started).TotalMilliseconds,
                failedChecks,
                context.ToolName,
                File.Exists(context.VersionFile) ? File.ReadAllText(context.VersionFile).Trim() : "unknown"));
        if (!write.Ok)
            Console.Error.WriteLine($"[doctor] WARN: failed to write run status: {write.Error}");

        return exitCode;
    }
}

internal sealed class StatsCommand : IDoctorCommand
{
    public Task<int> ExecuteAsync(DoctorContext context, string[] args, CancellationToken ct)
    {
        var verifyOnly = args.Contains("--check", StringComparer.OrdinalIgnoreCase) ||
                         args.Contains("--verify-only", StringComparer.OrdinalIgnoreCase);
        var handlers = DoctorFs.EnumerateFiles(Path.Combine(context.SrcRoot, "Xiuxian.Game.Commands"), "*.cs")
            .Select(DoctorFs.ReadAllTextSafe)
            .SelectMany(t => Regex.Matches(t, @"public\s+(?:sealed\s+|partial\s+)?class\s+([A-Za-z_]\w*Handler)\b").Cast<Match>().Select(m => m.Groups[1].Value))
            .Distinct(StringComparer.Ordinal)
            .Count();
        var commandRegs = Regex.Matches(
                DoctorFs.ReadAllTextSafe(Path.Combine(context.SrcRoot, "Xiuxian.Game.Commands", "Modules", "CommandRegistrationModules.cs")),
                @"Register<([A-Za-z_]\w+Handler)>")
            .Count;
        var testProjects = DoctorFs.EnumerateFiles(context.TestsRoot, "*.csproj").Count();
        var testCount = DoctorFs.EnumerateFiles(context.TestsRoot, "*.cs")
            .Select(DoctorFs.ReadAllTextSafe)
            .Sum(t => Regex.Matches(t, @"\[(Fact|Theory|TestMethod)\]").Count);
        var configFiles = DoctorFs.EnumerateFiles(context.DataGameRoot, "*.json").Count();
        var version = File.Exists(context.VersionFile) ? File.ReadAllText(context.VersionFile).Trim() : "unknown";
        var now = DateTimeOffset.UtcNow;

        var stats = new
        {
            tool = context.ToolName,
            generatedAtUtc = now.ToString("O"),
            version,
            commandRegistrations = commandRegs,
            commandHandlerTypes = handlers,
            testCount,
            testProjectCount = testProjects,
            configFileCount = configFiles
        };

        Directory.CreateDirectory(context.GeneratedDocsRoot);
        var jsonPath = Path.Combine(context.GeneratedDocsRoot, "project-stats.json");
        var mdPath = Path.Combine(context.GeneratedDocsRoot, "project-stats.md");
        var json = JsonSerializer.Serialize(stats, new JsonSerializerOptions { WriteIndented = true });
        var md = BuildMarkdown(stats);
        if (!verifyOnly)
        {
            File.WriteAllText(jsonPath, json, Encoding.UTF8);
            File.WriteAllText(mdPath, md, Encoding.UTF8);
            UpdateDocSection(Path.Combine(context.DocsRoot, "07-项目体检与优化方案.md"), md);
            UpdateDocSection(Path.Combine(context.DocsRoot, "00-文档索引.md"), md);
        }

        var report = new DoctorReport("stats");
        if (!File.Exists(jsonPath) || !File.Exists(mdPath))
            report.AddError("stats-files", context.GeneratedDocsRoot, "generated stats files missing. run `stats` first.");
        else if (verifyOnly)
        {
            var jsonOk = false;
            try
            {
                using var currentDoc = JsonDocument.Parse(File.ReadAllText(jsonPath, Encoding.UTF8));
                var cur = currentDoc.RootElement;
                jsonOk =
                    string.Equals(cur.GetProperty("version").GetString(), version, StringComparison.Ordinal) &&
                    cur.GetProperty("commandRegistrations").GetInt32() == commandRegs &&
                    cur.GetProperty("commandHandlerTypes").GetInt32() == handlers &&
                    cur.GetProperty("testCount").GetInt32() == testCount &&
                    cur.GetProperty("testProjectCount").GetInt32() == testProjects &&
                    cur.GetProperty("configFileCount").GetInt32() == configFiles;
            }
            catch
            {
                jsonOk = false;
            }
            if (!jsonOk)
                report.AddError("stats-stale", jsonPath, "project-stats.json is stale. run `stats` to regenerate.");
            var currentMd = Normalize(File.ReadAllText(mdPath, Encoding.UTF8));
            var mdOk =
                currentMd.Contains($"| Version | {version} |", StringComparison.Ordinal) &&
                currentMd.Contains($"| Command Registrations | {commandRegs} |", StringComparison.Ordinal) &&
                currentMd.Contains($"| Command Handler Types | {handlers} |", StringComparison.Ordinal) &&
                currentMd.Contains($"| Test Count | {testCount} |", StringComparison.Ordinal) &&
                currentMd.Contains($"| Test Project Count | {testProjects} |", StringComparison.Ordinal) &&
                currentMd.Contains($"| Config File Count | {configFiles} |", StringComparison.Ordinal);
            if (!mdOk)
                report.AddError("stats-stale", mdPath, "project-stats.md is stale. run `stats` to regenerate.");
        }

        Console.WriteLine(md);
        return Task.FromResult(report.PrintToConsole());
    }

    private static string BuildMarkdown(object statsObj)
    {
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(statsObj));
        var r = doc.RootElement;
        var lines = new[]
        {
            "# Project Stats (auto-generated)",
            "",
            $"Generated by `{r.GetProperty("tool").GetString()}` at `{r.GetProperty("generatedAtUtc").GetString()}`",
            "",
            "| Metric | Value |",
            "|---|---|",
            $"| Version | {r.GetProperty("version").GetString()} |",
            $"| Command Registrations | {r.GetProperty("commandRegistrations").GetInt32()} |",
            $"| Command Handler Types | {r.GetProperty("commandHandlerTypes").GetInt32()} |",
            $"| Test Count | {r.GetProperty("testCount").GetInt32()} |",
            $"| Test Project Count | {r.GetProperty("testProjectCount").GetInt32()} |",
            $"| Config File Count | {r.GetProperty("configFileCount").GetInt32()} |"
        };
        return string.Join(Environment.NewLine, lines);
    }

    private static void UpdateDocSection(string path, string markdown)
    {
        if (!File.Exists(path)) return;
        var text = File.ReadAllText(path, Encoding.UTF8);
        const string start = "<!-- PROJECT_STATS_START -->";
        const string end = "<!-- PROJECT_STATS_END -->";
        var block = $"{start}{Environment.NewLine}此区域由 Doctor 自动生成，请勿手改。{Environment.NewLine}{markdown}{Environment.NewLine}{end}";
        if (text.Contains(start) && text.Contains(end))
        {
            var i = text.IndexOf(start, StringComparison.Ordinal);
            var j = text.IndexOf(end, StringComparison.Ordinal);
            if (i >= 0 && j > i)
            {
                var newText = text[..i] + block + text[(j + end.Length)..];
                File.WriteAllText(path, newText, Encoding.UTF8);
            }
            return;
        }

        File.WriteAllText(path, text.TrimEnd() + Environment.NewLine + Environment.NewLine + block + Environment.NewLine, Encoding.UTF8);
    }

    private static string Normalize(string text)
        => text.Replace("\r\n", "\n", StringComparison.Ordinal).Trim();
}
