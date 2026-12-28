using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Av.Dialog.Controls;
using Av.Dropdown.Controls;
using Av.Theme.Runtime;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Av.DatePicker.Controls;
using Av.Toast.Controls;
using Xunit;
using static Av.Tests.Common.TestRepoPaths;

namespace Av.Theme.Tests;

/// <summary>
/// M20 主题兜底色与 TOML 令牌一致性回归测试：
/// 组件 Resources 回退画刷键必须全部有令牌，且 Light/Dark 兜底值必须与默认主题令牌生成值一致（防漂移）；
/// 暗色主题应用后组件资源查找必须命中主题字典覆盖，不能误用回退值。
/// </summary>
[Collection("Avalonia")]
public class ComponentBrushFallbackAuditTests : IDisposable
{
    private static readonly XNamespace XamlNs = "http://schemas.microsoft.com/winfx/2006/xaml";

    private static ThemeDefinition Build(bool isDark, ThemeOverrides? overrides = null)
        => ThemeBuilder.Build(new ThemeBuilder.Options
        {
            Name = isDark ? "M20AuditDark" : "M20AuditLight",
            IsDark = isDark,
            KeysTomlPath = KeysTomlPath,
            Overrides = overrides,
        }).Theme;

    public void Dispose()
    {
        ThemeManager.Instance.Apply(null);
    }

    private static ResourceDictionary? FindThemeDictionary()
    {
        var app = Application.Current;
        if (app == null) return null;
        foreach (var provider in app.Resources.MergedDictionaries)
        {
            if (provider is ResourceDictionary rd
                && rd.TryGetResource("Tag", null, out var tag)
                && Equals(tag, "AvTheme"))
                return rd;
        }
        return null;
    }

    private static Dictionary<string, Color> ResolveThemeBrushColors(ThemeDefinition theme)
    {
        ThemeManager.Instance.Apply(theme);
        var dict = FindThemeDictionary();
        Assert.NotNull(dict);
        var result = new Dictionary<string, Color>(StringComparer.OrdinalIgnoreCase);
        foreach (var key in theme.Semantic.Keys.Where(k => k.StartsWith("Av.Brush.", StringComparison.OrdinalIgnoreCase)))
        {
            if (dict!.TryGetResource(key, null, out var value))
            {
                if (value is SolidColorBrush brush) result[key] = brush.Color;
                else if (value is Color color) result[key] = color;
            }
        }
        return result;
    }

    private static Color ParseFallbackColor(string? raw)
    {
        Assert.False(string.IsNullOrWhiteSpace(raw), "回退画刷缺少 Color 值");
        return string.Equals(raw!.Trim(), "Transparent", StringComparison.OrdinalIgnoreCase)
            ? Colors.Transparent
            : Color.Parse(raw.Trim());
    }

    [AvaloniaFact]
    public void Component_Brush_Fallbacks_Match_Generated_Token_Theme_In_Light_And_Dark()
    {
        try
        {
            var lightTheme = Build(false);
            var darkTheme = Build(true);
            var lightColors = ResolveThemeBrushColors(lightTheme);
            var darkColors = ResolveThemeBrushColors(darkTheme);
            ThemeManager.Instance.Apply(null);

            var themeBrushKeys = new HashSet<string>(
                lightTheme.Semantic.Keys.Where(k => k.StartsWith("Av.Brush.", StringComparison.OrdinalIgnoreCase)),
                StringComparer.OrdinalIgnoreCase);

            var mismatches = new List<string>();
            var componentKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var projectDir in Directory.EnumerateDirectories(RepoRoot, "Av.*").OrderBy(d => d, StringComparer.Ordinal))
            {
                var themesDir = Path.Combine(projectDir, "Themes");
                if (!Directory.Exists(themesDir)) continue;
                foreach (var file in Directory.EnumerateFiles(themesDir, "*.Resources.axaml").OrderBy(f => f, StringComparer.Ordinal))
                {
                    var doc = XDocument.Load(file);
                    var root = doc.Root!;
                    var themeDicts = root.Descendants().FirstOrDefault(e => e.Name.LocalName == "ResourceDictionary.ThemeDictionaries");
                    var dicts = new List<(string Variant, XElement Element)>();
                    if (themeDicts != null)
                    {
                        foreach (var d in themeDicts.Elements().Where(e => e.Name.LocalName == "ResourceDictionary"))
                            dicts.Add((d.Attribute(XamlNs + "Key")?.Value ?? "Default", d));
                    }
                    else
                    {
                        dicts.Add(("Default", root));
                    }

                    var values = new Dictionary<string, Dictionary<string, Color>>(StringComparer.OrdinalIgnoreCase);
                    foreach (var (variant, dict) in dicts)
                    {
                        foreach (var el in dict.Elements().Where(e => e.Name.LocalName == "SolidColorBrush"))
                        {
                            var key = el.Attribute(XamlNs + "Key")?.Value;
                            if (key == null || !key.StartsWith("Av.Brush.", StringComparison.OrdinalIgnoreCase)) continue;
                            componentKeys.Add(key);
                            if (!values.TryGetValue(key, out var byVariant))
                                values[key] = byVariant = new Dictionary<string, Color>(StringComparer.OrdinalIgnoreCase);
                            byVariant[variant] = ParseFallbackColor(el.Attribute("Color")?.Value);
                        }
                    }

                    var shortName = Path.GetFileName(Path.GetDirectoryName(themesDir)) + "/" + Path.GetFileName(file);
                    foreach (var (key, byVariant) in values)
                    {
                        if (!themeBrushKeys.Contains(key))
                        {
                            mismatches.Add($"{shortName}: 组件有但令牌没有 {key}");
                            continue;
                        }
                        if (!lightColors.TryGetValue(key, out var expectedLight))
                        {
                            mismatches.Add($"{shortName}: 令牌 {key} 未解析出 Light 画刷");
                        }
                        else
                        {
                            if (!byVariant.TryGetValue("Light", out var lightFallback)
                                && !byVariant.TryGetValue("Default", out lightFallback))
                                mismatches.Add($"{shortName}: {key} 缺少 Light/Default 兜底色");
                            else if (lightFallback != expectedLight)
                                mismatches.Add($"{shortName}: {key} Light 兜底 {lightFallback} != 令牌 {expectedLight}");
                        }
                        if (!darkColors.TryGetValue(key, out var expectedDark))
                        {
                            mismatches.Add($"{shortName}: 令牌 {key} 未解析出 Dark 画刷");
                        }
                        else
                        {
                            if (!byVariant.TryGetValue("Dark", out var darkFallback)
                                && !byVariant.TryGetValue("Default", out darkFallback))
                                mismatches.Add($"{shortName}: {key} 缺少 Dark/Default 兜底色");
                            else if (darkFallback != expectedDark)
                                mismatches.Add($"{shortName}: {key} Dark 兜底 {darkFallback} != 令牌 {expectedDark}");
                        }
                    }
                }
            }

            Assert.True(componentKeys.Count > 0, "应扫描到组件 Av.Brush.* 兜底资源");
            Assert.True(mismatches.Count == 0, "组件兜底画刷与主题令牌不一致：\n" + string.Join("\n", mismatches));
        }
        finally
        {
            ThemeManager.Instance.Apply(null);
        }
    }

    [AvaloniaFact]
    public void Dark_Theme_Dictionary_Overrides_Component_Fallbacks_In_Dark_Variant()
    {
        var overrides = new ThemeOverrides { Name = "M20DarkOverrideCheck" };
        var checks = new (string Key, string Hex)[]
        {
            ("Av.Brush.DatePicker.Border.Focus", "#112233"),
            ("Av.Brush.Toast.ProgressBar.Fill.Warning", "#223344"),
            ("Av.Brush.Dialog.Background", "#334455"),
            ("Av.Brush.Dropdown.Item.Background", "#445566"),
        };
        foreach (var (key, hex) in checks)
            overrides.Overrides[key] = new SourceEntry(hex, null);

        var app = Application.Current!;
        var previousVariant = app.RequestedThemeVariant;
        var loadedStyles = new List<Styles>();
        Window? window = null;
        try
        {
            foreach (var source in new[]
            {
                "avares://Av.DatePicker/Themes/Generic.axaml",
                "avares://Av.Toast/Themes/Generic.axaml",
                "avares://Av.Dialog/Themes/Generic.axaml",
                "avares://Av.Dropdown/Themes/Generic.axaml",
            })
            {
                var styles = (Styles)AvaloniaXamlLoader.Load(new Uri(source));
                app.Styles.Add(styles);
                loadedStyles.Add(styles);
            }

            ThemeManager.Instance.Apply(Build(true, overrides));
            app.RequestedThemeVariant = ThemeVariant.Dark;

            var controls = new Control[]
            {
                new AvDatePicker(),
                new AvToastItem { Message = "提示" },
                new AvDialog(),
                new AvDropdown(),
            };
            var panel = new StackPanel();
            foreach (var c in controls) panel.Children.Add(c);
            window = new Window { Width = 400, Height = 300, Content = panel, RequestedThemeVariant = ThemeVariant.Dark };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            for (int i = 0; i < controls.Length; i++)
            {
                var (key, hex) = checks[i];
                Assert.True(controls[i].TryFindResource(key, out var value), $"{controls[i].GetType().Name} 未解析资源 {key}");
                var brush = Assert.IsType<SolidColorBrush>(value);
                Assert.Equal(Color.Parse(hex), brush.Color);
            }
        }
        finally
        {
            window?.Close();
            foreach (var styles in loadedStyles) app.Styles.Remove(styles);
            app.RequestedThemeVariant = previousVariant;
            ThemeManager.Instance.Apply(null);
        }
    }
}
