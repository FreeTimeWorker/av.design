using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;

namespace AvGallery.Controls;

/// <summary>
/// 浏览器端演示页页脚：保留使用示例代码复制与反射 API 表；
/// 桌面专属的「调整外观 → 主题编辑器」入口在浏览器端隐藏。
/// 组件 XML 文档已嵌入本程序集（ApiDocs.&lt;程序集名&gt;.xml），不再读磁盘。
/// </summary>
public partial class DemoFooter : UserControl
{
    public static readonly StyledProperty<string?> KeyProperty =
        AvaloniaProperty.Register<DemoFooter, string?>(nameof(Key));

    private static readonly ConcurrentDictionary<Assembly, Dictionary<string, string>> DocCache = new();

    public string? Key
    {
        get => GetValue(KeyProperty);
        set => SetValue(KeyProperty, value);
    }

    public DemoFooter()
    {
        InitializeComponent();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == KeyProperty)
            LoadEntry();
    }

    private DemoDocEntry? _entry;

    private void LoadEntry()
    {
        if (Key is null || !DemoDocsCatalog.Entries.TryGetValue(Key, out var entry))
        {
            _entry = null;
            IsVisible = false;
            return;
        }

        _entry = entry;
        IsVisible = true;
        CodeText.Text = entry.Snippet;
        AppearanceButton.IsVisible = false;

        if (entry.ApiType is null)
        {
            ApiCard.IsVisible = false;
            return;
        }

        var rows = BuildApiRows(entry.ApiType);
        ApiCard.IsVisible = rows.Count > 0;
        ApiTitle.Text = $"API · {entry.ApiType.Name}";
        ApiList.ItemsSource = rows;
    }

    private static List<ApiRow> BuildApiRows(Type type)
    {
        var docs = LoadDocs(type.Assembly);
        var props = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.GetMethod is not null && p.DeclaringType?.Namespace?.StartsWith("Av.", StringComparison.Ordinal) == true)
            .ToList();

        if (props.Count == 0)
        {
            props = type.GetProperties(BindingFlags.Public | BindingFlags.Static)
                .Where(p => p.DeclaringType == type)
                .ToList();
        }

        return props
            .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .Select(p =>
            {
                var memberKey = "P:" + $"{p.DeclaringType!.FullName}.{p.Name}";
                docs.TryGetValue(memberKey, out var summary);
                return new ApiRow(p.Name, FormatType(p.PropertyType), summary ?? string.Empty);
            })
            .ToList();
    }

    private static Dictionary<string, string> LoadDocs(Assembly assembly)
        => DocCache.GetOrAdd(assembly, static asm =>
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            var name = asm.GetName().Name;
            if (string.IsNullOrEmpty(name)) return result;
            try
            {
                using var stream = typeof(DemoFooter).Assembly.GetManifestResourceStream($"ApiDocs.{name}.xml");
                if (stream is null) return result;
                var doc = XDocument.Load(stream);
                foreach (var member in doc.Descendants("member"))
                {
                    var key = member.Attribute("name")?.Value;
                    if (string.IsNullOrEmpty(key)) continue;
                    var summary = member.Element("summary");
                    if (summary is null) continue;
                    var text = Regex.Replace(summary.Value, @"\s+", " ").Trim();
                    if (text.Length > 0) result[key] = text;
                }
            }
            catch
            {
                // XML 文档缺失或损坏时静默降级为空说明
            }
            return result;
        });

    private static string FormatType(Type type)
    {
        var underlying = Nullable.GetUnderlyingType(type);
        if (underlying is not null)
            return FormatType(underlying) + "?";

        if (type.IsGenericType)
        {
            var baseName = type.Name[..type.Name.IndexOf('`')];
            var args = string.Join(", ", type.GetGenericArguments().Select(FormatType));
            return $"{baseName}<{args}>";
        }

        return type.Name switch
        {
            "Boolean" => "bool",
            "String" => "string",
            "Double" => "double",
            "Int32" => "int",
            "Object" => "object",
            _ => type.Name,
        };
    }

    private async void OnCopyClick(object? sender, RoutedEventArgs e)
    {
        var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
        if (clipboard is null) return;
        try
        {
            await clipboard.SetTextAsync(CodeText.Text ?? string.Empty);
            CopyButton.Content = "已复制";
            await System.Threading.Tasks.Task.Delay(1200);
            CopyButton.Content = "复制代码";
        }
        catch
        {
            CopyButton.Content = "复制失败";
        }
    }

    private void OnAppearanceClick(object? sender, RoutedEventArgs e)
    {
        // 浏览器端不含主题编辑器页；按钮已隐藏。
    }

    private sealed record ApiRow(string Name, string TypeName, string Summary);
}
