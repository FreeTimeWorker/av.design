using Av.Button.Controls;
using System;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using AvGallery.Services;
using Av.Theme.Runtime;
using Av.Theme.Tokens;
using Av.Theme.Coloring;
using Av.Theme.Palettes;
using Av.Theme.Semantic;
using Av.Theme.Serialization;
using Av.Theme.Contrast;
using System.Collections.Generic;
using System.Linq;

namespace AvGallery.Views.ThemeDemo;

public partial class ThemeDemoView : UserControl
{
    private TextBox? _keysBox;
    private TextBox? _themeTomlBox;
    private StackPanel? _resourceListHost;
    private TextBox? _primaryHexBox;
    private TextBox? _themeNameBox;
    private AvButton? _loadDefaultBtn;
    private AvButton? _generateLightBtn;
    private AvButton? _generateDarkBtn;
    private AvButton? _applyThemeBtn;
    private ColorPicker? _primaryColorPicker;

    private AvButton? _refreshTomlListBtn;
    private ListBox? _tomlFilesList;
    private AvButton? _openTomlBtn;
    private StackPanel? _motionListHost;

    private ThemeDefinition? _lastBuilt;
    private DateTime _lastClickTime = DateTime.MinValue;
    private const int DoubleClickThresholdMs = 350;

    public ThemeDemoView()
    {
        InitializeComponent();
        WireEvents();
        LoadDefaultKeys();
        SyncColorPickerFromHex();
        RefreshIncludeTomlList();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
        _keysBox = this.FindControl<TextBox>("KeysBox");
        _themeTomlBox = this.FindControl<TextBox>("ThemeTomlBox");
        _resourceListHost = this.FindControl<StackPanel>("ResourceListHost");
        _primaryHexBox = this.FindControl<TextBox>("PrimaryHexBox");
        _themeNameBox = this.FindControl<TextBox>("ThemeNameBox");
        _loadDefaultBtn = this.FindControl<AvButton>("LoadDefaultBtn");
        _generateLightBtn = this.FindControl<AvButton>("GenerateLightBtn");
        _generateDarkBtn = this.FindControl<AvButton>("GenerateDarkBtn");
        _applyThemeBtn = this.FindControl<AvButton>("ApplyThemeBtn");
        _primaryColorPicker = this.FindControl<ColorPicker>("PrimaryColorPicker");
        _refreshTomlListBtn = this.FindControl<AvButton>("RefreshTomlListBtn");
        _tomlFilesList = this.FindControl<ListBox>("TomlFilesList");
        _openTomlBtn = this.FindControl<AvButton>("OpenTomlBtn");
        _motionListHost = this.FindControl<StackPanel>("MotionListHost");
    }

    private void WireEvents()
    {
        if (_loadDefaultBtn != null) _loadDefaultBtn.Click += (_, _) => LoadDefaultKeys();
        if (_generateLightBtn != null) _generateLightBtn.Click += (_, _) => Generate(false);
        if (_generateDarkBtn != null) _generateDarkBtn.Click += (_, _) => Generate(true);
        if (_applyThemeBtn != null) _applyThemeBtn.Click += (_, _) => ApplyLast();
        if (_primaryColorPicker != null)
        {
            _primaryColorPicker.ColorChanged += (_, e) =>
            {
                var c = e.NewColor;
                if (_primaryHexBox != null)
                    _primaryHexBox.Text = $"#{c.R:X2}{c.G:X2}{c.B:X2}";
            };
        }
        if (_primaryHexBox != null)
        {
            _primaryHexBox.LostFocus += (_, _) => SyncColorPickerFromHex();
        }
        if (_refreshTomlListBtn != null) _refreshTomlListBtn.Click += (_, _) => RefreshIncludeTomlList();
        if (_openTomlBtn != null) _openTomlBtn.Click += async (_, _) => await OpenSelectedIncludeFile();
        if (_tomlFilesList != null) _tomlFilesList.PointerPressed += TomlFilesList_OnPointerPressed;
    }

    private void TomlFilesList_OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        var now = DateTime.UtcNow;
        if ((now - _lastClickTime).TotalMilliseconds <= DoubleClickThresholdMs)
        {
            // double click
            _ = OpenSelectedIncludeFile();
        }
        _lastClickTime = now;
    }

    /// <summary>
    /// 主题源码目录：包内置主题的<b>用户可写工作副本</b>（%LOCALAPPDATA%\AvGallery\theme-src）。
    /// 不假设"运行目录下有个 Themes/ 目录"（Gallery 是 NuGet 消费方，磁盘上没有该目录），
    /// 也不直接编辑包的物化目录（%TEMP%\Av.Design\&lt;版本&gt; 是缓存，见 <see cref="ThemeService"/>）。
    /// </summary>
    private string ThemesDirectory => ThemeService.WorkingThemeDirectory;

    private void SyncColorPickerFromHex()
    {
        if (_primaryHexBox == null || _primaryColorPicker == null) return;
        var hex = _primaryHexBox.Text?.Trim();
        if (string.IsNullOrWhiteSpace(hex)) return;
        try
        {
            var okl = ThemeBuilder.FromHex(hex);
            var rgb = okl.ToRgb();
            _primaryColorPicker.Color = rgb;
        }
        catch { }
    }

    private void LoadDefaultKeys()
    {
        try
        {
            // 取工作副本的 keys.toml（首次访问会把包内置主题整树复制到 %LOCALAPPDATA%\AvGallery\theme-src）
            var path = Path.Combine(ThemeService.WorkingThemeDirectory, "keys.toml");
            if (File.Exists(path))
            {
                if (_keysBox != null)
                    _keysBox.Text = File.ReadAllText(path);
            }
            else
            {
                if (_keysBox != null)
                    _keysBox.Text = "# 未找到工作副本 keys.toml（%LOCALAPPDATA%\\AvGallery\\theme-src）\n";
            }
        }
        catch (Exception ex)
        {
            if (_keysBox != null)
                _keysBox.Text = $"# Failed to load keys.toml: {ex.Message}";
        }
    }

    private void Generate(bool isDark)
    {
        if (_keysBox == null || _primaryHexBox == null || _themeNameBox == null) return;
        var keys = _keysBox.Text ?? string.Empty;
        if (string.IsNullOrWhiteSpace(keys)) return;
        var primaryHex = _primaryHexBox.Text?.Trim();
        if (string.IsNullOrWhiteSpace(primaryHex)) primaryHex = "#3F65F5";
        var themeName = _themeNameBox.Text?.Trim();
        if (string.IsNullOrWhiteSpace(themeName)) themeName = isDark ? "Generated Dark" : "Generated Light";

        try
        {
            var result = App.ThemeService.ApplyRuntimeKeys(keys, isDark, themeName!, primaryHex!);
            if (result != null)
            {
                if (_themeTomlBox != null)
                    _themeTomlBox.Text = result.Toml ?? "# no toml";
                _lastBuilt = result.Theme;
                CaptureApplied();
                BuildResourceList();
                BuildMotionList();
            }
        }
        catch (Exception ex)
        {
            if (_themeTomlBox != null)
                _themeTomlBox.Text = $"# 鐢熸垚澶辫触: {ex.Message}";
        }
    }

    private void ApplyLast()
    {
        if (_lastBuilt == null) return;
        ThemeManager.Instance.Apply(_lastBuilt);
        CaptureApplied();
        BuildResourceList();
        BuildMotionList();
    }

    private void CaptureApplied()
    {
        var app = Application.Current;
        if (app != null)
        {
            foreach (var md in app.Resources.MergedDictionaries)
            {
                if (md is ResourceDictionary rd && rd.TryGetResource("Tag", null, out var tagVal) && Equals(tagVal, "AvTheme"))
                {
                    AvThemeDemoState.Toml = _themeTomlBox?.Text;
                    AvThemeDemoState.CaptureResources(rd);
                    break;
                }
            }
        }
    }

    private void BuildResourceList()
    {
        if (_resourceListHost == null) return;
        _resourceListHost.Children.Clear();
        foreach (var entry in AvThemeDemoState.Resources)
        {
            var row = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = 6 };
            var keyBlock = new TextBlock { Text = entry.Key, FontFamily = new FontFamily("Consolas"), FontSize = 12 };
            var valBlock = new TextBlock { Text = entry.Value, FontFamily = new FontFamily("Consolas"), FontSize = 12 };
            row.Children.Add(keyBlock);
            row.Children.Add(valBlock);
            row.PointerPressed += async (_, pe) =>
            {
                if (pe.ClickCount == 2)
                {
                    var text = entry.Key;
                    var top = TopLevel.GetTopLevel(this);
                    if (top?.Clipboard != null) await top.Clipboard.SetTextAsync(text);
                }
            };
            _resourceListHost.Children.Add(row);
        }
    }

    private void BuildMotionList()
    {
        if (_motionListHost == null) return;
        _motionListHost.Children.Clear();

        var motion = AvThemeDemoState.Resources
            .Where(k => k.Key.StartsWith("Av.Duration.", StringComparison.OrdinalIgnoreCase) ||
                        k.Key.StartsWith("Av.Easing.", StringComparison.OrdinalIgnoreCase) ||
                        k.Key.StartsWith("Av.Transition.", StringComparison.OrdinalIgnoreCase))
            .OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var entry in motion)
        {
            var row = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = 6 };
            row.Children.Add(new TextBlock { Text = entry.Key, FontFamily = new FontFamily("Consolas"), FontSize = 12 });
            row.Children.Add(new TextBlock { Text = entry.Value, FontFamily = new FontFamily("Consolas"), FontSize = 12 });
            _motionListHost.Children.Add(row);
        }
    }

    private void RefreshIncludeTomlList()
    {
        if (_tomlFilesList == null) return;
        try
        {
            var dir = ThemesDirectory;
            if (!Directory.Exists(dir)) return;
            var files = Directory.GetFiles(dir, "*.toml", SearchOption.AllDirectories)
                .Select(p => p.Substring(dir.Length + 1))
                .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
                .ToList();
            _tomlFilesList.ItemsSource = files;
        }
        catch { }
    }

    private async System.Threading.Tasks.Task OpenSelectedIncludeFile()
    {
        if (_tomlFilesList?.SelectedItem is not string rel) return;
        var full = Path.Combine(ThemesDirectory, rel);
        try
        {
            var win = new IncludeTomlEditorWindow();
            win.LoadFile(full);
            var top = TopLevel.GetTopLevel(this) as Window;
            if (top != null) await win.ShowDialog(top); else win.Show();
        }
        catch (Exception ex)
        {
            var top = TopLevel.GetTopLevel(this) as Window;
            if (top != null)
            {
                await new Window
                {
                    Width = 400,
                    Height = 200,
                    Content = new TextBlock { Text = $"鎵撳紑澶辫触: {ex.Message}", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(16) },
                    Title = "閿欒"
                }.ShowDialog(top);
            }
        }
    }

    private async void TomlFilesList_OnDoubleTapped(object? sender, TappedEventArgs e)
    {
        await OpenSelectedIncludeFile();
    }
}
