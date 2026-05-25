namespace Xiuxian.Desktop.Config;

public sealed class ConfigFormBuildOptions
{
    public static ConfigFormBuildOptions Default { get; } = new();

    public int CollectionPage { get; init; }
    public int CollectionPageSize { get; init; } = 15;
    public string? CollectionFilter { get; init; }
}
