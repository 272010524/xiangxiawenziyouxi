namespace Xiuxian.Game.Abstractions.Admin;

/// <summary>玩法配置文件列表项（文件名 + 中文显示名）。</summary>
public sealed record ConfigFileListItem(string FileName, string DisplayName, bool SupportsVisualEditor);

public enum ConfigFieldKind
{
    Text,
    Integer,
    Long,
    Decimal,
    Boolean,
    SectionHeader,
    CollectionHeader
}

/// <summary>动态表单一行（由 Desktop 反射构建）。</summary>
public sealed class ConfigFormFieldDescriptor
{
    public required string Label { get; init; }
    public required ConfigFieldKind Kind { get; init; }
    public required string ValueText { get; set; }
    public bool IsReadOnly { get; init; }
    public int IndentLevel { get; init; }
    public bool IsSectionHeader { get; init; }
    /// <summary>用于写回根模型的属性路径，如 "Recipes[0].Name"。</summary>
    public required string PropertyPath { get; init; }
}
