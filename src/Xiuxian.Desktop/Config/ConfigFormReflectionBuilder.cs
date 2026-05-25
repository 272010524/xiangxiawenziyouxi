using System.Collections;
using System.Reflection;
using System.Windows;
using System.Text.Json;
using Xiuxian.Game.Abstractions.Admin;
using Xiuxian.Game.Content.Admin;

namespace Xiuxian.Desktop.Config;

public static class ConfigFormReflectionBuilder
{
    private const int DefaultMaxCollectionItems = 24;
    private const int MaxDepth = 4;

    public static List<ConfigFormFieldRow> BuildFields(object root, ConfigFormBuildOptions? options = null)
    {
        options ??= ConfigFormBuildOptions.Default;
        var rows = new List<ConfigFormFieldRow>();
        AppendObject(rows, root, "", 0, root, options);
        return rows;
    }

    public static (bool Ok, string? Error) ApplyFields(object root, IEnumerable<ConfigFormFieldRow> rows)
    {
        foreach (var row in rows.Where(r => !r.IsSectionHeader && !r.IsReadOnly))
        {
            if (!TrySetByPath(root, row.PropertyPath, row.Kind, row.ValueText, out var err))
                return (false, err);
        }

        return (true, null);
    }

    private static void AppendObject(List<ConfigFormFieldRow> rows, object target, string pathPrefix, int depth, object root, ConfigFormBuildOptions options)
    {
        if (depth > MaxDepth) return;
        foreach (var prop in target.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)
                     .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase))
        {
            if (!ConfigUiMetadata.IsBrowsable(prop)) continue;
            var path = string.IsNullOrEmpty(pathPrefix) ? prop.Name : $"{pathPrefix}.{prop.Name}";
            var value = prop.GetValue(target);
            AppendMember(rows, prop.PropertyType, value, path, depth, root, prop, ConfigUiMetadata.IsReadOnly(prop), options);
        }
    }

    private static void AppendMember(
        List<ConfigFormFieldRow> rows,
        Type propType,
        object? value,
        string path,
        int depth,
        object root,
        PropertyInfo prop,
        bool readOnly,
        ConfigFormBuildOptions options)
    {
        var label = ConfigUiMetadata.GetLabel(prop);

        if (IsDictionary(propType))
        {
            rows.Add(new ConfigFormFieldRow
            {
                Label = label,
                Kind = ConfigFieldKind.Text,
                ValueText = FormatDictionary(value),
                PropertyPath = path,
                IsReadOnly = readOnly,
                IndentLevel = depth
            });
            return;
        }

        if (TryGetEnumerableElementType(propType, out var elemType))
        {
            if (value is null)
            {
                rows.Add(new ConfigFormFieldRow
                {
                    Label = label,
                    Kind = ConfigFieldKind.Text,
                    ValueText = "(空列表)",
                    PropertyPath = path,
                    IsReadOnly = true,
                    IndentLevel = depth
                });
                return;
            }

            if (value is not IList list)
                return;

            var indices = Enumerable.Range(0, list.Count)
                .Where(i => list[i] is null || ItemMatchesFilter(list[i]!, options.CollectionFilter))
                .ToList();
            var pageSize = GetEffectivePageSize(prop, options);
            var page = Math.Max(0, options.CollectionPage);
            var pageCount = indices.Count == 0 ? 0 : (int)Math.Ceiling(indices.Count / (double)pageSize);
            if (page >= pageCount && pageCount > 0) page = pageCount - 1;

            var header = indices.Count == 0
                ? $"【{label}】无匹配项"
                : pageCount > 1
                    ? $"【{label}】共 {indices.Count} 项 · 第 {page + 1}/{pageCount} 页"
                    : $"【{label}】共 {indices.Count} 项";
            rows.Add(new ConfigFormFieldRow
            {
                Label = header,
                Kind = ConfigFieldKind.CollectionHeader,
                ValueText = "",
                PropertyPath = path,
                IsReadOnly = true,
                IsSectionHeader = true,
                IndentLevel = depth
            });

            var slice = indices.Skip(page * pageSize).Take(pageSize).ToList();
            foreach (var i in slice)
            {
                var itemPath = $"{path}[{i}]";
                var item = list[i];
                if (item is null) continue;
                if (IsSimple(elemType))
                {
                    rows.Add(LeafRow($"{label}[{i}]", itemPath, item, elemType, depth + 1, readOnly));
                }
                else
                {
                    rows.Add(new ConfigFormFieldRow
                    {
                        Label = $"{label} 第 {i + 1} 项",
                        Kind = ConfigFieldKind.SectionHeader,
                        ValueText = "",
                        PropertyPath = itemPath,
                        IsReadOnly = true,
                        IsSectionHeader = true,
                        IndentLevel = depth + 1
                    });
                    AppendObject(rows, item, itemPath, depth + 2, root, options);
                }
            }

            return;
        }

        if (IsSimple(propType))
        {
            rows.Add(LeafRow(label, path, value, propType, depth, readOnly));
            return;
        }

        if (value is null)
            value = Activator.CreateInstance(propType);

        if (value is not null && !IsSimple(propType))
        {
            rows.Add(new ConfigFormFieldRow
            {
                Label = $"【{label}】",
                Kind = ConfigFieldKind.SectionHeader,
                ValueText = "",
                PropertyPath = path,
                IsReadOnly = true,
                IsSectionHeader = true,
                IndentLevel = depth
            });
            AppendObject(rows, value, path, depth + 1, root, options);
        }
    }

    private static int GetEffectivePageSize(PropertyInfo prop, ConfigFormBuildOptions options)
    {
        if (!string.IsNullOrWhiteSpace(options.CollectionFilter) || options.CollectionPage > 0)
            return Math.Max(5, options.CollectionPageSize);
        return GetCollectionLimit(prop);
    }

    private static bool ItemMatchesFilter(object item, string? filter)
    {
        if (string.IsNullOrWhiteSpace(filter)) return true;
        var f = filter.Trim();
        foreach (var prop in item.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (prop.PropertyType != typeof(string) && !IsSimple(prop.PropertyType)) continue;
            var v = prop.GetValue(item)?.ToString();
            if (v is not null && v.Contains(f, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private static ConfigFormFieldRow LeafRow(string label, string path, object? value, Type type, int depth, bool readOnly)
    {
        var kind = MapKind(type);
        if (path.EndsWith(".Id", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".Key", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".Version", StringComparison.OrdinalIgnoreCase))
            readOnly = true;

        return new ConfigFormFieldRow
        {
            Label = label,
            Kind = kind,
            ValueText = FormatValue(value, kind),
            PropertyPath = path,
            IsReadOnly = readOnly,
            IndentLevel = depth
        };
    }

    private static ConfigFieldKind MapKind(Type type)
    {
        var u = Nullable.GetUnderlyingType(type) ?? type;
        if (u == typeof(bool)) return ConfigFieldKind.Boolean;
        if (u == typeof(int) || u == typeof(short) || u == typeof(byte)) return ConfigFieldKind.Integer;
        if (u == typeof(long)) return ConfigFieldKind.Long;
        if (u == typeof(double) || u == typeof(float) || u == typeof(decimal)) return ConfigFieldKind.Decimal;
        return ConfigFieldKind.Text;
    }

    private static bool IsSimple(Type type)
    {
        var u = Nullable.GetUnderlyingType(type) ?? type;
        return u.IsPrimitive || u == typeof(string) || u == typeof(decimal) || u.IsEnum;
    }

    private static int GetCollectionLimit(PropertyInfo prop)
    {
        var owner = prop.DeclaringType?.Name ?? "";
        if (owner == "ItemsConfigFile" && prop.Name == "Items") return 12;
        if (owner is "MapsConfigFile" or "CodexConfigFile" or "RealmsConfigFile") return 16;
        return DefaultMaxCollectionItems;
    }

    private static bool IsDictionary(Type t) =>
        t.IsGenericType && t.GetGenericTypeDefinition() == typeof(Dictionary<,>);

    private static bool TryGetEnumerableElementType(Type type, out Type elem)
    {
        elem = typeof(object);
        if (type == typeof(string)) return false;
        if (type.IsArray)
        {
            elem = type.GetElementType()!;
            return true;
        }

        if (type.IsGenericType)
        {
            var def = type.GetGenericTypeDefinition();
            if (def == typeof(List<>) || def == typeof(IList<>))
            {
                elem = type.GetGenericArguments()[0];
                return true;
            }
        }

        return typeof(IList).IsAssignableFrom(type);
    }

    private static string FormatValue(object? value, ConfigFieldKind kind) => kind switch
    {
        ConfigFieldKind.Boolean => value is true ? "true" : "false",
        _ => value?.ToString() ?? ""
    };

    private static string FormatDictionary(object? value)
    {
        if (value is not IDictionary dict || dict.Count == 0) return "";
        var parts = new List<string>();
        foreach (DictionaryEntry e in dict)
            parts.Add($"{e.Key}={e.Value}");
        return string.Join(", ", parts);
    }

    private static bool TrySetByPath(object root, string path, ConfigFieldKind kind, string text, out string? error)
    {
        error = null;
        var segments = ParsePath(path);
        if (segments.Count == 0)
        {
            error = "无效路径";
            return false;
        }

        object? current = root;
        for (var i = 0; i < segments.Count - 1; i++)
        {
            current = Navigate(current, segments[i], out error);
            if (current is null) return false;
        }

        var last = segments[^1];
        if (last.Index >= 0)
        {
            error = $"无法写入索引段：{path}";
            return false;
        }

        var prop = current!.GetType().GetProperty(last.Name);
        if (prop is null)
        {
            error = $"属性不存在：{path}";
            return false;
        }

        try
        {
            if (IsDictionary(prop.PropertyType))
            {
                var dict = prop.GetValue(current) as IDictionary
                           ?? Activator.CreateInstance(prop.PropertyType) as IDictionary;
                dict!.Clear();
                foreach (var part in text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    var kv = part.Split('=', 2, StringSplitOptions.TrimEntries);
                    if (kv.Length != 2) continue;
                    var valType = prop.PropertyType.GetGenericArguments()[1];
                    dict[kv[0]] = ConvertTo(kv[1], valType)!;
                }

                prop.SetValue(current, dict);
                return true;
            }

            var converted = ConvertTo(text, Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType);
            prop.SetValue(current, converted);
            return true;
        }
        catch (Exception ex)
        {
            error = $"{path}：{ex.Message}";
            return false;
        }
    }

    private static object? Navigate(object? current, PathSegment seg, out string? error)
    {
        error = null;
        if (current is null) return null;
        var prop = current.GetType().GetProperty(seg.Name);
        if (prop is null)
        {
            error = $"属性不存在：{seg.Name}";
            return null;
        }

        if (seg.Index < 0)
            return prop.GetValue(current);

        var list = prop.GetValue(current) as IList;
        if (list is null)
        {
            error = $"不是列表：{seg.Name}";
            return null;
        }

        if (seg.Index >= list.Count)
        {
            error = $"索引越界：{seg.Name}[{seg.Index}]";
            return null;
        }

        return list[seg.Index];
    }

    private static object? ConvertTo(string text, Type target)
    {
        var u = Nullable.GetUnderlyingType(target) ?? target;
        if (u == typeof(string)) return text;
        if (u == typeof(bool)) return bool.Parse(text);
        if (u == typeof(int)) return int.Parse(text);
        if (u == typeof(long)) return long.Parse(text);
        if (u == typeof(double)) return double.Parse(text);
        if (u == typeof(float)) return float.Parse(text);
        if (u == typeof(decimal)) return decimal.Parse(text);
        if (u.IsEnum) return Enum.Parse(u, text, ignoreCase: true);
        if (u == typeof(List<string>))
            return text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        return JsonSerializer.Deserialize(text, target);
    }

    private static List<PathSegment> ParsePath(string path)
    {
        var list = new List<PathSegment>();
        foreach (var raw in path.Split('.', StringSplitOptions.RemoveEmptyEntries))
        {
            var bracket = raw.IndexOf('[');
            if (bracket < 0)
            {
                list.Add(new PathSegment(raw, -1));
                continue;
            }

            var name = raw[..bracket];
            var idx = int.Parse(raw[(bracket + 1)..^1]);
            list.Add(new PathSegment(name, idx));
        }

        return list;
    }

    private readonly record struct PathSegment(string Name, int Index);
}

public sealed class ConfigFormFieldRow
{
    public required string Label { get; init; }
    public required ConfigFieldKind Kind { get; init; }
    public required string ValueText { get; set; }
    public bool IsReadOnly { get; init; }
    public int IndentLevel { get; init; }
    public bool IsSectionHeader { get; init; }
    public required string PropertyPath { get; init; }
    public Thickness RowMargin => new(IndentLevel * 16, 4, 0, 4);

    public bool BoolValue
    {
        get => bool.TryParse(ValueText, out var b) && b;
        set => ValueText = value ? "true" : "false";
    }
}
