namespace Xiuxian.Desktop.ViewModels;

/// <summary>发放物品下拉项（强类型，避免 ComboBox.Text 在只读模式下不显示）。</summary>
public sealed class ItemPickOption
{
    public required string Key { get; init; }
    public required string Label { get; init; }

    public override string ToString() => Label;
}
