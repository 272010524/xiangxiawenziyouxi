using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Xiuxian.Tools.Doctor;

internal sealed record DoctorIssue(string Rule, string Target, string Message, bool IsError = true);

internal sealed class DoctorReport(string title)
{
    private readonly List<DoctorIssue> _issues = [];
    public string Title { get; } = title;
    public IReadOnlyList<DoctorIssue> Issues => _issues;
    public bool HasErrors => _issues.Any(x => x.IsError);

    public void AddError(string rule, string target, string message) => _issues.Add(new(rule, target, message, true));
    public void AddWarning(string rule, string target, string message) => _issues.Add(new(rule, target, message, false));

    public int PrintToConsole()
    {
        Console.WriteLine($"== {Title} ==");
        if (_issues.Count == 0)
        {
            Console.WriteLine("PASS: no issues.");
            return 0;
        }

        foreach (var i in _issues)
        {
            var level = i.IsError ? "ERROR" : "WARN";
            Console.WriteLine($"[{level}] {i.Rule} | {i.Target} | {i.Message}");
        }

        var errors = _issues.Count(x => x.IsError);
        var warns = _issues.Count - errors;
        Console.WriteLine($"Summary: errors={errors}, warnings={warns}");
        return errors == 0 ? 0 : 1;
    }
}

internal sealed class DoctorContext(string repoRoot)
{
    public string RepoRoot { get; } = repoRoot;
    public string SrcRoot => Path.Combine(repoRoot, "src");
    public string DocsRoot => Path.Combine(repoRoot, "docs");
    public string TestsRoot => Path.Combine(repoRoot, "tests");
    public string DataGameRoot => Path.Combine(repoRoot, "data", "assets", "game");
    public string SolutionFile => Path.Combine(repoRoot, "Xiuxian.sln");
    public string VersionFile => Path.Combine(repoRoot, "VERSION");
    public string GeneratedDocsRoot => Path.Combine(DocsRoot, "generated");
    public string RuntimeRoot => Path.Combine(repoRoot, "data", "runtime");
    public string LastRunStatusFile => Path.Combine(RuntimeRoot, "doctor-last-run.json");
    public string ToolName => "Xiuxian.Tools.Doctor";

    public static DoctorContext CreateDefault()
    {
        var cwd = Directory.GetCurrentDirectory();
        var dir = new DirectoryInfo(cwd);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Xiuxian.sln")))
                return new DoctorContext(dir.FullName);
            dir = dir.Parent;
        }

        throw new InvalidOperationException("Could not locate Xiuxian.sln from current directory.");
    }
}

internal sealed record DoctorRunStatus(
    DateTimeOffset LastRunAt,
    string Status,
    int ExitCode,
    long DurationMs,
    IReadOnlyList<string> FailedChecks,
    string ToolVersion,
    string ProjectVersion);

internal static class DoctorRunStatusStore
{
    public static (bool Ok, string? Error) TryWrite(DoctorContext context, DoctorRunStatus status)
    {
        try
        {
            Directory.CreateDirectory(context.RuntimeRoot);
            var payload = JsonSerializer.Serialize(
                new
                {
                    lastRunAt = status.LastRunAt.ToString("O"),
                    status = status.Status,
                    exitCode = status.ExitCode,
                    durationMs = status.DurationMs,
                    failedChecks = status.FailedChecks,
                    toolVersion = status.ToolVersion,
                    projectVersion = status.ProjectVersion
                },
                new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(context.LastRunStatusFile, payload, Encoding.UTF8);
            return (true, null);
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }
}

internal interface IDoctorCommand
{
    Task<int> ExecuteAsync(DoctorContext context, string[] args, CancellationToken ct);
}

internal static class DoctorFs
{
    public static IEnumerable<string> EnumerateFiles(string root, string pattern) =>
        Directory.Exists(root) ? Directory.EnumerateFiles(root, pattern, SearchOption.AllDirectories) : [];

    public static string ReadAllTextSafe(string path) => File.ReadAllText(path, Encoding.UTF8);

    public static IEnumerable<(string Namespace, string ClassName, string Path)> ScanPublicClasses(string srcRoot)
    {
        var regexNs = new Regex(@"namespace\s+([\w\.]+)\s*;", RegexOptions.Compiled);
        var regexClass = new Regex(@"public\s+(?:sealed\s+|abstract\s+|partial\s+)?class\s+([A-Za-z_]\w*)", RegexOptions.Compiled);
        foreach (var file in EnumerateFiles(srcRoot, "*.cs"))
        {
            if (file.Contains(@"\obj\", StringComparison.OrdinalIgnoreCase) ||
                file.Contains(@"\bin\", StringComparison.OrdinalIgnoreCase))
                continue;
            var text = ReadAllTextSafe(file);
            var ns = regexNs.Match(text).Groups[1].Value;
            foreach (Match m in regexClass.Matches(text))
                yield return (ns, m.Groups[1].Value, file);
        }
    }

    public static JsonDocument ParseJson(string path)
    {
        var text = File.ReadAllText(path, Encoding.UTF8);
        return JsonDocument.Parse(text);
    }
}

internal sealed class HelpCommand : IDoctorCommand
{
    public Task<int> ExecuteAsync(DoctorContext context, string[] args, CancellationToken ct)
    {
        Console.WriteLine("Xiuxian Doctor usage:");
        Console.WriteLine("  dotnet run --project tools/Xiuxian.Tools.Doctor -- check");
        Console.WriteLine("  dotnet run --project tools/Xiuxian.Tools.Doctor -- stats");
        Console.WriteLine("  dotnet run --project tools/Xiuxian.Tools.Doctor -- stats --check");
        Console.WriteLine("  dotnet run --project tools/Xiuxian.Tools.Doctor -- validate-commands");
        Console.WriteLine("  dotnet run --project tools/Xiuxian.Tools.Doctor -- validate-config");
        Console.WriteLine("  dotnet run --project tools/Xiuxian.Tools.Doctor -- validate-files");
        return Task.FromResult(1);
    }
}
