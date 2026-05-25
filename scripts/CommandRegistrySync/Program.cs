using System.Text.Json;
using System.Text.RegularExpressions;

var repoRoot = args.Length > 0 ? args[0] : FindRepoRoot();
var handlersDir = Path.Combine(repoRoot, "src", "Xiuxian.Game.Commands", "Handlers");
var extPath = Path.Combine(repoRoot, "src", "Xiuxian.Game.Commands", "ServiceCollectionExtensions.cs");
var outJson = Path.Combine(repoRoot, "data", "assets", "game", "commands.json");
var outMd = Path.Combine(repoRoot, "docs", "09-指令注册表.md");

var registerRe = new Regex(@"RegisterHandler<(\w+Handler)>", RegexOptions.Compiled);
var nameRe = new Regex(@"public\s+(?:override\s+)?string\s+Name\s*=>\s*""([^""]+)""", RegexOptions.Compiled);
var ctorNameRe = new Regex(@":\s*\w+\([^)]*,\s*""[^""]*"",\s*""([^""]+)""\)", RegexOptions.Compiled);
var aliasesRe = new Regex(@"public\s+IEnumerable<string>\s+Aliases\s*=>\s*(.+?);", RegexOptions.Singleline);

var extText = await File.ReadAllTextAsync(extPath);
var typeNames = registerRe.Matches(extText).Select(m => m.Groups[1].Value).Distinct().ToList();

var entries = new List<CommandEntry>();
foreach (var typeName in typeNames)
{
    var file = FindHandlerFile(handlersDir, typeName);
    if (file is null)
    {
        Console.Error.WriteLine("WARN: missing file for " + typeName);
        continue;
    }
    var text = await File.ReadAllTextAsync(file);
    var block = ExtractHandlerBlock(text, typeName);
    if (block is null)
    {
        Console.Error.WriteLine("WARN: no class block for " + typeName);
        continue;
    }
    var nameMatch = nameRe.Match(block);
    string name;
    if (nameMatch.Success)
        name = nameMatch.Groups[1].Value;
    else if (ctorNameRe.Match(block).Success)
        name = ctorNameRe.Match(block).Groups[1].Value;
    else
    {
        Console.Error.WriteLine("WARN: no Name for " + typeName);
        continue;
    }
    var aliases = ParseAliases(aliasesRe.Match(block));
    var handlerKey = typeName.EndsWith("Handler", StringComparison.Ordinal) ? typeName[..^7] : typeName;
    entries.Add(new CommandEntry(name, handlerKey, "", aliases));
}

var sorted = entries.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ThenBy(e => e.Handler).ToList();
var payload = new
{
    version = 1,
    note = "auto-generated from ServiceCollectionExtensions RegisterHandler list",
    commands = sorted.Select(e => new { name = e.Name, handler = e.Handler, help = e.Help, aliases = e.Aliases })
};
Directory.CreateDirectory(Path.GetDirectoryName(outJson)!);
await File.WriteAllTextAsync(outJson, JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true }));

var md = new List<string>
{
    "# 指令注册表（自动生成）",
    "",
    $"已注册 Handler：**{sorted.Count}**（与 `RegisterHandler<T>` 一致）",
    "",
    "| 指令名 | 别名 | Handler |",
    "|--------|------|---------|"
};
foreach (var e in sorted)
{
    var aliasCell = e.Aliases.Count == 0 ? "—" : string.Join("、", e.Aliases);
    md.Add($"| {e.Name} | {aliasCell} | `{e.Handler}` |");
}
await File.WriteAllTextAsync(outMd, string.Join(Environment.NewLine, md));

Console.WriteLine($"OK {sorted.Count} commands -> {outJson}");

static string? ExtractHandlerBlock(string fileText, string typeName)
{
    var marker = $"class {typeName}";
    var start = fileText.IndexOf(marker, StringComparison.Ordinal);
    if (start < 0) return null;
    var slice = fileText[start..];
    var innerClassRe = new Regex(@"(?:public\s+)?(?:sealed\s+)?class\s+(\w+Handler)\b", RegexOptions.Compiled);
    var matches = innerClassRe.Matches(slice);
    return matches.Count <= 1 ? slice : slice[..matches[1].Index];
}

static List<string> ParseAliases(Match match)
{
    if (!match.Success) return [];
    var body = match.Groups[1].Value;
    if (body.Contains("Empty", StringComparison.Ordinal)) return [];
    var list = new List<string>();
    foreach (Match m in Regex.Matches(body, @"""([^""]+)"""))
        list.Add(m.Groups[1].Value);
    return list;
}

static string? FindHandlerFile(string handlersDir, string typeName)
{
    foreach (var file in Directory.GetFiles(handlersDir, "*.cs", SearchOption.AllDirectories))
    {
        var text = File.ReadAllText(file);
        if (text.Contains($"class {typeName}", StringComparison.Ordinal) ||
            text.Contains($"sealed class {typeName}", StringComparison.Ordinal))
            return file;
    }
    return null;
}

static string FindRepoRoot()
{
    var dir = Directory.GetCurrentDirectory();
    for (var i = 0; i < 8; i++)
    {
        if (File.Exists(Path.Combine(dir, "Xiuxian.sln")))
            return dir;
        var parent = Directory.GetParent(dir);
        if (parent is null) break;
        dir = parent.FullName;
    }
    throw new InvalidOperationException("Xiuxian.sln not found");
}

file sealed record CommandEntry(string Name, string Handler, string Help, List<string> Aliases);
