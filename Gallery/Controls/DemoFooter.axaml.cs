using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using AvGallery.RouteConfig;
using AvGallery.Views.ThemeEditor;

namespace AvGallery.Controls;

/// <summary>演示页页脚：使用示例代码 + 可复制的 XAML + 反射生成的 API 属性表 + 跳转主题编辑器。</summary>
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
        AppearanceButton.IsVisible = entry.ThemeComponent is not null;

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
                var memberKey = (p.GetMethod?.IsStatic == true ? "P:" : "P:") + $"{p.DeclaringType!.FullName}.{p.Name}";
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
            var path = Path.Combine(AppContext.BaseDirectory, name + ".xml");
            if (!File.Exists(path)) return result;
            try
            {
                var doc = XDocument.Load(path);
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
        if (_entry?.ThemeComponent is not { } component) return;
        ThemeEditorView.PendingComponent = component;
        App.NavigationService.NavigateTo(Routes.ThemeEditorDemo);
    }

    private sealed record ApiRow(string Name, string TypeName, string Summary);
}
