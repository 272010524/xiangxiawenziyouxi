namespace Xiuxian.Game.Content.Models;

public sealed class TextTemplatesConfigFile
{
    public int Version { get; set; } = 1;
    public string ErrorPrefix { get; set; } = "❌";
    public Dictionary<string, string> Errors { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> Common { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}
