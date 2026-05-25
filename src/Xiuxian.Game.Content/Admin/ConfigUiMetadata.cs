using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace Xiuxian.Game.Content.Admin;

public static class ConfigUiMetadata
{
    public static bool IsBrowsable(PropertyInfo property) =>
        property.GetCustomAttribute<BrowsableAttribute>()?.Browsable != false;

    public static bool IsReadOnly(PropertyInfo property) =>
        property.GetCustomAttribute<ReadOnlyAttribute>()?.IsReadOnly == true
        || !property.CanWrite;

    public static string GetLabel(MemberInfo member, string? fallbackPrefix = null)
    {
        if (member.GetCustomAttribute<DisplayAttribute>() is { } d && !string.IsNullOrWhiteSpace(d.Name))
            return d.Name!;

        var key = member is PropertyInfo p
            ? $"{p.DeclaringType?.Name}.{p.Name}"
            : member.Name;
        if (ConfigPropertyLabelCatalog.TryGet(key, out var label))
            return label;
        if (member is PropertyInfo prop && ConfigPropertyLabelCatalog.TryGet(prop.Name, out label))
            return label;

        var humanized = ConfigLabelHumanizer.Humanize(member.Name);
        return fallbackPrefix is null ? humanized : $"{fallbackPrefix} · {humanized}";
    }
}
