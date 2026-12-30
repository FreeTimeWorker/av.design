using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;   // ClipboardExtensions.SetTextAsync（Avalonia 12 起为扩展方法）
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Av.Select;
using Av.Theme.Runtime;

namespace AvGallery.Views.ThemeEditor;

public partial class ThemeEditorView : UserControl
{
    private static readonly string[] PaletteRoles =
        { "Primary", "Secondary", "Neutral", "Info", "Success", "Warning", "Error" };

    private static readonly string[] PaletteSteps =
        { "50", "100", "200", "300", "400", "500", "600", "700", "800", "900" };

    private static readonly IBrush SwatchFallback = new SolidColorBrush(Color.Parse("#55999999"));
    private static IBrush OverrideTint => ThemeBrush("Av.Brush.Warning.500", Color.Parse("#B45309"), 0.12);
    private static IBrush OverrideAccent => ThemeBrush("Av.Brush.Warning.500", Color.Parse("#B45309"));
    private static IBrush SecondaryText => ThemeBrush("Av.Brush.Text.Secondary", Color.FromArgb(0x8A, 0, 0, 0));
    private static IBrush AmberText => ThemeBrush("Av.Brush.Warning.500", Color.Parse("#B45309"));
    private static IBrush ConfigCardBackground => ThemeBrush("Av.Brush.Surface.Raised", Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF));
    private static IBrush ConfigCardBorder => ThemeBrush("Av.Brush.Neutral.200", Color.FromArgb(0xFF, 0xE2, 0xE8, 0xF0));
    private static IBrush SwatchOutline => ThemeBrush("Av.Brush.Neutral.300", Color.FromArgb(0xFF, 0xCB, 0xD5, 0xE1));

    private static IBrush ThemeBrush(string key, Color fallback, double? alpha = null)
    {
        IBrush brush = Application.Current is { } app && app.TryFindResource(key, out var res) && res is IBrush resolved
            ? resolved
            : new SolidColorBrush(fallback);
        if (alpha is double a && brush is ISolidColorBrush solid)
            return new SolidColorBrush(solid.Color, a);
        return brush;
    }

    /// <summary>从演示页「调整外观」跳转过来时预选的组件名（一次性消费）。</summary>
    public static string? PendingComponent { get; set; }

    private ThemeEditorSession? _session;
    private string? _keysPath;
    private string _currentComponent = "";
    private readonly Dictionary<string, Control?> _samples = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Button"] = null, ["Select"] = null, ["TextBox"] = null, ["NumberInput"] = null,
        ["CheckBox"] = null, ["Switch"] = null, ["Slider"] = null, ["Progress"] = null,
        ["Tag"] = null, ["Card"] = null, ["Divider"] = null
    };
    private readonly Dictionary<string, ConfigRowState> _rowStates = new(StringComparer.Ordinal);
    private readonly Dictionary<string, TextBlock> _groupCountTexts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, CheckBox> _batchChecks = new(StringComparer.Ordinal);
    private bool _batchMode;
    private bool _initializing = true;

    public ThemeEditorView()
    {
        InitializeComponent();
        RegisterSamples();

        _keysPath = App.ThemeService.KeysTomlPath;
        if (_keysPath == null || !File.Exists(_keysPath))
        {
            StatusText.Text = "未找到 keys.toml（主题引擎不可用）";
            _initializing = false;
            return;
        }

        var isDark = App.ThemeService.IsDarkTheme;
        _session = new ThemeEditorSession(_keysPath, new ThemeOverrides { Name = "我的主题" });
        _session.SetIsDark(isDark);

        BuildPresetCards();
        SetDefaultSavePath();
        ThemeNameBox.Text = _session.Overrides.Name;
        SyncShellState(isDark);

        _session.Apply();
        RefreshAll();
        _initializing = false;

        // 色板微调器（左栏 ② Expander 内容，折叠态下照常构建）
        EnsureTuner();
        RefreshTunerData();

        // 默认选中 Button（首个带样例组件）；由演示页「调整外观」跳转时可预选指定组件
        BuildCompSelect();
        var comps = (CompSelect.ItemsSource ?? Array.Empty<string>()).OfType<string>().ToList();
        var requested = PendingComponent;
        PendingComponent = null;
        var defaultComp = (!string.IsNullOrEmpty(requested) && comps.Contains(requested))
            ? requested
            : comps.FirstOrDefault(c => c == "Button") ?? comps.FirstOrDefault();
        CompSelect.SelectedItem = defaultComp; // 若触发事件则已选中；否则兜底一次
        if (_currentComponent.Length == 0 && defaultComp != null)
            SelectComponent(defaultComp);
    }

    // ==================== 样例注册（XAML 控件 → 组件名） ====================

    private void RegisterSamples()
    {
        _samples["Button"] = SmpButton;
        _samples["Select"] = SmpSelect;
        _samples["TextBox"] = SmpTextBox;
        _samples["NumberInput"] = SmpNumberInput;
        _samples["CheckBox"] = SmpCheckBox;
        _samples["Switch"] = SmpSwitch;
        _samples["Slider"] = SmpSlider;
        _samples["Progress"] = SmpProgress;
        _samples["Tag"] = SmpTag;
        _samples["Card"] = SmpCard;
        _samples["Divider"] = SmpDivider;
    }

    // ==================== 组件选择（下拉框） ====================

    private void BuildCompSelect()
    {
        if (_session?.Current == null) return;
        var comps = ThemeConfigMapper.GetAvailableComponents(_session.Current).ToList();
        CompSelect.ItemsSource = comps;
        CompCountText.Text = $"共 {comps.Count} 个组件 · 可输入过滤";
    }

    private void CompSelect_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (CompSelect.SelectedItem is string comp && comp.Length > 0)
            SelectComponent(comp);
    }

    private void SelectComponent(string comp)
    {
        if (_session?.Current == null) return;
        _currentComponent = comp;
        ShowSample(comp);
        BuildConfigPanel(comp);
    }

    private void ShowSample(string comp)
    {
        var host = _samples.TryGetValue(comp, out var c) ? c : null;
        foreach (var kv in _samples)
        {
            if (kv.Value != null) kv.Value.IsVisible = string.Equals(kv.Key, comp, StringComparison.OrdinalIgnoreCase);
        }
        SmpHint.IsVisible = host == null;
        if (host == null)
        {
            SmpHintText.Text = $"“{comp}”为数据承载型组件，未内嵌静态样例（{comp}Demo 页即其预览）。";
        }
        SampleTitle.Text = $"{comp} — 实时预览";
    }

    // ==================== 顶栏 / P1 ====================

    private void BuildPresetCards()
    {
        foreach (var preset in ThemePresets.All)
        {
            var dot = new Border
            {
                Width = 14, Height = 14, CornerRadius = new CornerRadius(3),
                Background = new SolidColorBrush(Color.Parse(preset.PrimaryHex)),
                VerticalAlignment = VerticalAlignment.Center
            };
            var label = new TextBlock { Text = preset.Name, FontSize = 11, VerticalAlignment = VerticalAlignment.Center };
            var card = new Button
            {
                Classes = { "presetCard" },
                Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, Children = { dot, label } }
            };
            var hex = preset.PrimaryHex;
            card.Click += (_, _) => ApplyPrimaryColor(hex, preset.Name);
            PresetHost.Children.Add(card);
        }
    }

    /// <summary>
    /// 用户主题（*.user.toml）默认落点：<c>%LOCALAPPDATA%\AvGallery\</c>。
    /// 包内置主题目录在 %TEMP% 下、可被清理，且属于包的内容，不作为用户文件默认位置；
    /// 路径框仍可自由改成任意可写路径。
    /// </summary>
    private void SetDefaultSavePath()
    {
        var userDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AvGallery");
        var fileName = SanitizeFileName(_session!.Overrides.Name) + ".user.toml";
        SavePathBox.Text = Path.Combine(userDir, fileName);
    }

    private static string SanitizeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var sb = new System.Text.StringBuilder();
        foreach (var c in name)
            sb.Append(invalid.Contains(c) ? '_' : c);
        return sb.ToString();
    }

    private void SyncShellState(bool isDark)
    {
        LightRadio.IsChecked = !isDark;
        DarkRadio.IsChecked = isDark;
        App.ThemeService.NotifyExternalApply(isDark);
    }

    private void RefreshAll()
    {
        if (_session == null) return;
        RefreshSummary();
        SyncRoleHexInputs();
        RefreshTunerData();
        if (!string.IsNullOrEmpty(_currentComponent) && _session.Current != null)
            BuildConfigPanel(_currentComponent);
    }

    private void RefreshSummary()
    {
        if (_session == null)
        {
            OverrideSummaryText.Text = "";
        }
        else
        {
            var text = $"已覆盖 {_session.Overrides.Overrides.Count} 键 · {_session.Overrides.BaseColors.Count} 角色色";
            var steps = TotalPaletteSteps(_session);
            if (steps > 0) text += $" · {steps} 档色阶";
            OverrideSummaryText.Text = text;
        }
        if (BtnUndo != null)
        {
            BtnUndo.IsEnabled = _session?.CanUndo == true;
            BtnRedo.IsEnabled = _session?.CanRedo == true;
        }
    }

    private static int TotalPaletteSteps(ThemeEditorSession session)
        => session.Overrides.PaletteSteps.Values.Sum(d => d.Count);

    private void BtnUndo_Click(object? sender, RoutedEventArgs e)
    {
        if (_session == null) return;
        if (_session.Undo()) AfterUndoRedo("已撤销上一步");
    }

    private void BtnRedo_Click(object? sender, RoutedEventArgs e)
    {
        if (_session == null) return;
        if (_session.Redo()) AfterUndoRedo("已重做");
    }

    private void AfterUndoRedo(string message)
    {
        ThemeNameBox.Text = _session!.Overrides.Name;
        SetDefaultSavePath();
        RefreshAll();
        StatusText.Text = message;
    }

    private void ThemeNameBox_TextChanged(object? sender, TextChangedEventArgs e)
    {
        if (_session == null) return;
        _session.Overrides.Name = ThemeNameBox.Text ?? "";
        SetDefaultSavePath();
    }

    private void LightRadio_Click(object? sender, RoutedEventArgs e)
    {
        if (_initializing || _session == null || LightRadio.IsChecked != true) return;
        DarkRadio.IsChecked = false;
        _session.SetIsDark(false);
        SyncShellState(false);
    }

    private void DarkRadio_Click(object? sender, RoutedEventArgs e)
    {
        if (_initializing || _session == null || DarkRadio.IsChecked != true) return;
        LightRadio.IsChecked = false;
        _session.SetIsDark(true);
        SyncShellState(true);
    }

    private void BtnRevertAll_Click(object? sender, RoutedEventArgs e)
    {
        if (_session == null) return;
        _session.Overrides.Overrides.Clear();
        Commit("已移除全部逐键覆盖（角色基准色保留）");
    }

    private void BtnResetSession_Click(object? sender, RoutedEventArgs e)
    {
        if (_session == null) return;
        _session.Overrides.ClearAll();
        Commit("已重置为库默认主题");
        SyncRoleHexInputs();
    }

    private void BtnCompReset_Click(object? sender, RoutedEventArgs e)
    {
        if (_session == null || _currentComponent.Length == 0) return;
        var removed = _session.Overrides.Overrides.Keys
            .Where(k => IsComponentKey(k, _currentComponent))
            .ToList();
        foreach (var key in removed) _session.Overrides.Overrides.Remove(key);
        Commit($"已恢复“{_currentComponent}”全部 {removed.Count} 项覆盖");
    }

    private static bool IsComponentKey(string fullKey, string comp)
    {
        var seg = fullKey.Split('.', StringSplitOptions.RemoveEmptyEntries);
        return seg.Length >= 3 && seg[0] == "Av" &&
               string.Equals(seg[2], comp, StringComparison.OrdinalIgnoreCase);
    }

    private void BtnSaveTheme_Click(object? sender, RoutedEventArgs e)
    {
        if (_session == null) return;
        try
        {
            var path = SavePathBox.Text?.Trim();
            if (string.IsNullOrWhiteSpace(path)) throw new InvalidOperationException("保存路径为空");
            ThemeUserFile.Save(path, _session.Overrides);
            StatusText.Text = $"已保存：{path}";
        }
        catch (Exception ex) { StatusText.Text = $"保存失败：{ex.Message}"; }
    }

    private void BtnLoadTheme_Click(object? sender, RoutedEventArgs e)
    {
        if (_session == null) return;
        try
        {
            var path = SavePathBox.Text?.Trim();
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) throw new FileNotFoundException("文件不存在", path ?? "");
            var overrides = ThemeUserFile.Load(path);
            _session.ReplaceOverrides(overrides);
            ThemeNameBox.Text = overrides.Name;
            RefreshAll();
            StatusText.Text = $"已加载：{path}";
        }
        catch (Exception ex) { StatusText.Text = $"加载失败：{ex.Message}"; }
    }

    /// <summary>
    /// 复制「把这份主题用到你自己的项目」所需的接入代码（csproj 一行 + App.axaml.cs 一段）。
    /// 说明文档：包内 documentation/guides/user-theme.md。
    /// </summary>
    private void BtnCopySnippet_Click(object? sender, RoutedEventArgs e)
    {
        var snippet =
            "// ① 把主题编辑器导出的 " + ThemeFileName() + " 放进项目的 Themes/ 目录\r\n" +
            "// ② csproj 里让它跟随输出：\r\n" +
            "//    <ItemGroup>\r\n" +
            "//      <None Update=\"Themes\\**\\*.user.toml\" CopyToOutputDirectory=\"PreserveNewest\" />\r\n" +
            "//    </ItemGroup>\r\n" +
            "// ③ App.axaml.cs 的 AvDesignHost.Configure(); 之后接上：\r\n" +
            "var themeDir = Path.Combine(AppContext.BaseDirectory, \"Themes\");\r\n" +
            "var userTheme = Directory.Exists(themeDir)\r\n" +
            "    ? Directory.EnumerateFiles(themeDir, \"*.user.toml\").OrderBy(f => f, StringComparer.Ordinal).FirstOrDefault()\r\n" +
            "    : null;\r\n" +
            "if (userTheme != null) AvDesignHost.UseUserTheme(userTheme);   // 宿主记住覆盖，切明暗自动保留";

        var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
        if (clipboard == null) { StatusText.Text = "剪贴板不可用"; return; }
        _ = clipboard.SetTextAsync(snippet).ContinueWith(t =>
            StatusText.Text = t.IsCompletedSuccessfully ? "接入代码已复制到剪贴板" : "复制失败",
            TaskScheduler.FromCurrentSynchronizationContext());
    }

    private string ThemeFileName()
        => SanitizeFileName(string.IsNullOrWhiteSpace(_session?.Overrides.Name) ? "MyTheme" : _session!.Overrides.Name) + ".user.toml";

    private void ApplyPrimaryColor(string hex, string? presetName = null)
    {
        if (_session == null) return;
        if (!TryNormalizeHex(hex, out var norm)) { StatusText.Text = $"无效颜色：{hex}"; return; }
        _session.Overrides.BaseColors["Primary"] = norm;
        if (presetName != null) ThemeNameBox.Text = presetName;
        CustomHexBox.Text = norm;
        Commit($"已应用主色 {norm}（其余角色自动派生）");
        SyncRoleHexInputs();
    }

    private void CustomColorPicker_ColorChanged(object? sender, ColorChangedEventArgs e)
    {
        if (_initializing || _session == null) return;
        var c = e.NewColor;
        var hex = $"#{c.R:X2}{c.G:X2}{c.B:X2}";
        _session.Overrides.BaseColors["Primary"] = hex;
        CustomHexBox.Text = hex;
        Commit($"已应用主色 {hex}");
    }

    private void CustomHexBox_LostFocus(object? sender, RoutedEventArgs e)
    {
        if (_session == null) return;
        var text = CustomHexBox.Text?.Trim();
        if (string.IsNullOrEmpty(text)) return;
        ApplyPrimaryColor(text);
    }

    private void RoleHex_LostFocus(object? sender, RoutedEventArgs e)
    {
        if (_session == null || sender is not TextBox box) return;
        var role = RoleOfBox(box);
        if (role == null) return;
        var text = box.Text?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            _session.Overrides.BaseColors.Remove(role);
            Commit($"{role} 已恢复默认派生");
            return;
        }
        if (!TryNormalizeHex(text, out var norm)) { StatusText.Text = $"无效颜色：{text}"; return; }
        _session.Overrides.BaseColors[role] = norm;
        Commit($"{role} = {norm}");
    }

    private static string? RoleOfBox(TextBox box) => box.Name switch
    {
        nameof(PrimaryHexBox) => "Primary",
        nameof(SecondaryHexBox) => "Secondary",
        nameof(NeutralHexBox) => "Neutral",
        nameof(InfoHexBox) => "Info",
        nameof(SuccessHexBox) => "Success",
        nameof(WarningHexBox) => "Warning",
        nameof(ErrorHexBox) => "Error",
        _ => null
    };

    private void SyncRoleHexInputs()
    {
        if (_session == null) return;
        void Sync(TextBox box, string role)
            => box.Text = _session.Overrides.BaseColors.TryGetValue(role, out var hex) ? hex : "";
        Sync(PrimaryHexBox, "Primary");
        Sync(SecondaryHexBox, "Secondary");
        Sync(NeutralHexBox, "Neutral");
        Sync(InfoHexBox, "Info");
        Sync(SuccessHexBox, "Success");
        Sync(WarningHexBox, "Warning");
        Sync(ErrorHexBox, "Error");
    }

    private static bool TryNormalizeHex(string text, out string norm)
    {
        norm = "";
        try
        {
            var color = Color.Parse(text);
            norm = $"#{color.R:X2}{color.G:X2}{color.B:X2}";
            return true;
        }
        catch { return false; }
    }

    // ==================== P2：配置面板 ====================

    private void BuildConfigPanel(string comp)
    {
        ConfigHost.Children.Clear();
        _rowStates.Clear();
        _groupCountTexts.Clear();
        _batchChecks.Clear();
        if (_session?.Current == null) return;

        var groups = ThemeConfigMapper.BuildForComponent(_session.Current, _session.Overrides, comp);

        foreach (var group in groups)
        {
            var card = new Border
            {
                Background = ConfigCardBackground,
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(14, 8, 14, 10),
                BorderBrush = ConfigCardBorder,
                BorderThickness = new Thickness(1),
                Child = new StackPanel { Spacing = 2 }
            };
            var stack = (StackPanel)card.Child!;

            // 组头：标题 + 右侧计数
            var header = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("*,Auto"),
                Margin = new Thickness(0, 0, 0, 2)
            };
            header.Children.Add(new TextBlock
            {
                Text = group.Title,
                FontSize = 13,
                FontWeight = FontWeight.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            });
            var countText = new TextBlock
            {
                FontSize = 11,
                Foreground = SecondaryText,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(countText, 1);
            header.Children.Add(countText);
            _groupCountTexts[group.Title] = countText;
            stack.Children.Add(header);

            foreach (var item in group.Items)
            {
                var state = CreateItemRow(item);
                stack.Children.Add(state.RowBorder);
                _rowStates[item.FullKey] = state;
            }
            ConfigHost.Children.Add(card);
        }

        UpdateConfigSummaryTexts();
    }

    /// <summary>行内编辑状态：持有该行控件引用，逐项改动后原地刷新（不重建面板，取色弹层不被打断）。</summary>
    private sealed class ConfigRowState
    {
        public string FullKey { get; init; } = "";
        public string Display { get; init; } = "";
        public ConfigValueKind Kind { get; init; }
        public Border RowBorder { get; init; } = null!;
        public Border Accent { get; init; } = null!;
        public Border Swatch { get; init; } = null!;
        public TextBox Editor { get; init; } = null!;
        public TextBox? AlphaBox { get; init; }
        public Button Revert { get; init; } = null!;
    }

    private ConfigRowState CreateItemRow(ThemeConfigItem item)
    {
        var row = new Border
        {
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(4, 2, 6, 2),
            Margin = new Thickness(0, 1),
            Background = item.IsOverride ? OverrideTint : Brushes.Transparent
        };

        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,Auto,188,*,Auto"),
            ColumnSpacing = 6
        };
        row.Child = grid;

        // 批量模式行首复选框（隐藏时列宽自动归零）
        var check = new CheckBox
        {
            IsVisible = _batchMode,
            IsChecked = false,
            VerticalAlignment = VerticalAlignment.Center,
            Padding = new Thickness(0)
        };
        ToolTip.SetTip(check, "加入批量选择");
        grid.Children.Add(check);
        check.Click += (_, _) => RefreshBatchCount();

        // 覆盖标记竖条（琥珀）
        var accent = new Border
        {
            Width = 3,
            Height = 14,
            CornerRadius = new CornerRadius(1.5),
            Background = OverrideAccent,
            IsVisible = item.IsOverride,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 2, 0)
        };
        grid.Children.Add(accent);
        Grid.SetColumn(accent, 1);

        // 名称（提示 = 全键名 + 来源描述）
        var nameText = new TextBlock
        {
            Text = item.Display,
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        ToolTip.SetTip(nameText, $"{item.FullKey}\n{item.Describe}");
        grid.Children.Add(nameText);
        Grid.SetColumn(nameText, 2);

        // 值区：色块(仅颜色) + 输入框 + 透明度(仅颜色)
        var valueHost = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"),
            ColumnSpacing = 6,
            VerticalAlignment = VerticalAlignment.Center
        };
        grid.Children.Add(valueHost);
        Grid.SetColumn(valueHost, 3);

        Border? swatch = null;
        if (item.Kind == ConfigValueKind.Color)
        {
            swatch = new Border
            {
                Width = 24,
                Height = 22,
                CornerRadius = new CornerRadius(4),
                Background = item.PreviewBrush ?? SwatchFallback,
                BorderBrush = SwatchOutline,
                BorderThickness = new Thickness(1),
                Cursor = new Cursor(StandardCursorType.Hand),
                VerticalAlignment = VerticalAlignment.Center
            };
            ToolTip.SetTip(swatch, "点此取色：打开颜色选择器，取色即生效");
            valueHost.Children.Add(swatch);
        }

        var editor = new TextBox
        {
            FontFamily = new FontFamily("Consolas"),
            FontSize = 11.5,
            VerticalContentAlignment = VerticalAlignment.Center,
            MinWidth = 110,
            IsReadOnly = item.Kind == ConfigValueKind.ReadOnly,
            Text = item.ValueText,
            PlaceholderText = item.Kind switch
            {
                ConfigValueKind.Color => "#hex / Primary:500",
                ConfigValueKind.Number => "数值",
                ConfigValueKind.Thickness => "如 8 或 12,6,12,6",
                _ => ""
            }
        };
        valueHost.Children.Add(editor);
        Grid.SetColumn(editor, 1);
        ToolTip.SetTip(editor, $"{item.FullKey}\n{item.Describe}");

        TextBox? alphaBox = null;
        if (item.Kind == ConfigValueKind.Color)
        {
            alphaBox = new TextBox
            {
                Width = 54,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11.5,
                VerticalContentAlignment = VerticalAlignment.Center,
                PlaceholderText = "α"
            };
            ToolTip.SetTip(alphaBox, "透明度 0~1，留空 = 不透明");
            if (_session?.Current?.Semantic.TryGetValue(item.FullKey, out var sr0) == true && sr0.Alpha is { } a0)
                alphaBox.Text = a0.ToString("0.###", CultureInfo.InvariantCulture);
            valueHost.Children.Add(alphaBox);
            Grid.SetColumn(alphaBox, 2);
        }

        // 单条恢复（仅已覆盖显示）
        var revert = new Button
        {
            Content = "恢复",
            FontSize = 11,
            Padding = new Thickness(8, 1),
            IsVisible = item.IsOverride,
            VerticalAlignment = VerticalAlignment.Center
        };
        ToolTip.SetTip(revert, "恢复为规则推导值");
        grid.Children.Add(revert);
        Grid.SetColumn(revert, 4);

        var state = new ConfigRowState
        {
            FullKey = item.FullKey,
            Display = item.Display,
            Kind = item.Kind,
            RowBorder = row,
            Accent = accent,
            Swatch = swatch!,
            Editor = editor,
            AlphaBox = alphaBox,
            Revert = revert
        };
        _batchChecks[item.FullKey] = check;

        if (swatch != null)
            swatch.PointerPressed += (_, _) => ShowRowColorPicker(state);
        editor.KeyDown += (_, e) => { if (e.Key == Key.Enter) CommitRowValue(state, editor.Text); };
        editor.LostFocus += (_, _) => CommitRowValue(state, editor.Text);
        if (alphaBox != null)
        {
            alphaBox.KeyDown += (_, e) => { if (e.Key == Key.Enter) CommitAlpha(state); };
            alphaBox.LostFocus += (_, _) => CommitAlpha(state);
        }
        revert.Click += (_, _) => RevertRow(state);

        // 初始覆盖态视觉（BuildConfigPanel 已保证会话与当前主题就绪）
        RefreshRowVisuals(state, _session!.Current!);
        return state;
    }

    /// <summary>当前语义 → 行内视觉（背景/标记/色块/值文本/透明度）。</summary>
    private void RefreshRowVisuals(ConfigRowState state, ThemeDefinition theme)
    {
        if (!theme.Semantic.TryGetValue(state.FullKey, out var sr)) return;
        var isOverride = _session?.Overrides.Overrides.ContainsKey(state.FullKey) == true;

        state.RowBorder.Background = isOverride ? OverrideTint : Brushes.Transparent;
        state.Accent.IsVisible = isOverride;
        state.Revert.IsVisible = isOverride;

        if (state.Kind == ConfigValueKind.Color)
        {
            var hex = ThemeConfigMapper.ResolveColor(theme, sr);
            if (hex != null)
            {
                state.Swatch.Background = new SolidColorBrush(Color.Parse(hex));
                state.Editor.Text = sr.Source.StartsWith("#", StringComparison.Ordinal) ? sr.Source : hex;
            }
            else
            {
                state.Swatch.Background = SwatchFallback;
                state.Editor.Text = sr.Source;
            }
            if (state.AlphaBox != null)
                state.AlphaBox.Text = sr.Alpha is { } a
                    ? a.ToString("0.###", CultureInfo.InvariantCulture)
                    : "";
        }
        else
        {
            state.Editor.Text = sr.Source.StartsWith("literal:", StringComparison.OrdinalIgnoreCase)
                ? sr.Source["literal:".Length..]
                : sr.Source;
        }
    }

    private void UpdateConfigSummaryTexts()
    {
        if (_session?.Current == null || string.IsNullOrEmpty(_currentComponent)) return;
        var groups = ThemeConfigMapper.BuildForComponent(_session.Current, _session.Overrides, _currentComponent);
        var total = groups.Sum(g => g.Items.Count);
        var overridden = groups.Sum(g => g.Items.Count(i => i.IsOverride));

        ConfigTitle.Text = $"{_currentComponent} — 随主题可配置项（共 {total} 项）";
        ConfigSubtitle.Text = overridden == 0
            ? "全部为规则推导值：颜色点左侧色块取色，或直接输 #hex / 角色:档（如 Primary:500）；数字/厚度/文本直接改；留空 = 恢复推导。"
            : $"已定制 {overridden} 项（行首琥珀条标记）· 点色块取色或直接改值；留空或点“恢复”还原推导值。";

        foreach (var group in groups)
        {
            if (!_groupCountTexts.TryGetValue(group.Title, out var tb)) continue;
            var n = group.Items.Count(i => i.IsOverride);
            tb.Text = n > 0 ? $"已定制 {n} 项" : $"{group.Items.Count} 项";
            tb.Foreground = n > 0 ? AmberText : SecondaryText;
        }
    }

    // ==================== 取色弹层 ====================

    private void ShowRowColorPicker(ConfigRowState state)
    {
        if (_session?.Current == null || state.Kind != ConfigValueKind.Color) return;
        if (!_session.Current.Semantic.TryGetValue(state.FullKey, out var sr)) return;
        var hex = ThemeConfigMapper.ResolveColor(_session.Current, sr);
        if (hex == null) return;

        Color color;
        try { color = Color.Parse(hex); }
        catch { color = Colors.Gray; }

        var picker = new ColorPicker { Color = color, Width = 250 };
        var flyout = new Flyout { Content = picker };
        picker.ColorChanged += (_, e) =>
        {
            var c = e.NewColor;
            ApplyColorOverride(state, $"#{c.R:X2}{c.G:X2}{c.B:X2}");
        };
        flyout.ShowAt(state.Swatch);
    }

    private void ApplyColorOverride(ConfigRowState state, string hex)
    {
        if (_session == null) return;
        _session.Overrides.Overrides[state.FullKey] = new SourceEntry(hex, CurrentAlpha(state.FullKey));
        _session.Apply();
        RefreshRowVisuals(state, _session.Current!);
        AfterRowChange($"已覆盖：{state.Display} → {hex}");
    }

    // ==================== 行内提交 ====================

    private void CommitRowValue(ConfigRowState state, string? text)
    {
        if (_session == null || state.Kind == ConfigValueKind.ReadOnly) return;
        var raw = text?.Trim();
        var fullKey = state.FullKey;

        // 留空 => 恢复推导
        if (string.IsNullOrWhiteSpace(raw))
        {
            if (_session.Overrides.Overrides.Remove(fullKey))
            {
                _session.Apply();
                RefreshRowVisuals(state, _session.Current!);
                AfterRowChange($"已恢复推导：{state.Display}");
            }
            return;
        }

        var existingFrom = _session.Overrides.Overrides.TryGetValue(fullKey, out var ex)
            ? ex.From
            : (_session.Current?.Semantic.TryGetValue(fullKey, out var s0) == true ? s0.Source : null);

        string? from;
        switch (state.Kind)
        {
            case ConfigValueKind.Color:
                if (TryNormalizeHex(raw, out var hex)) from = hex;
                else if (TryPaletteShortcut(raw, out var pal)) from = pal;
                else if (raw.StartsWith("palette:", StringComparison.OrdinalIgnoreCase)
                         || raw.StartsWith("oklch:", StringComparison.OrdinalIgnoreCase)
                         || raw.StartsWith("color:", StringComparison.OrdinalIgnoreCase)
                         || raw.StartsWith("brush:", StringComparison.OrdinalIgnoreCase))
                    from = raw;
                else
                {
                    StatusText.Text = $"“{raw}”不是有效颜色——用 #hex 或 角色:档（如 Primary:500）";
                    return;
                }
                break;
            case ConfigValueKind.Number:
                if (double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var num))
                    from = $"literal:{num.ToString("0.####", CultureInfo.InvariantCulture)}";
                else
                {
                    StatusText.Text = $"“{raw}”不是有效数值";
                    return;
                }
                break;
            case ConfigValueKind.Thickness:
            case ConfigValueKind.Text:
                from = $"literal:{raw}";
                break;
            default:
                return;
        }

        if (from == existingFrom) return; // 未变化

        _session.Overrides.Overrides[fullKey] = new SourceEntry(from, CurrentAlpha(fullKey));
        _session.Apply();
        RefreshRowVisuals(state, _session.Current!);
        AfterRowChange(from.StartsWith("#", StringComparison.Ordinal) ? $"已覆盖：{state.Display} → 直接色 {from}" : $"已覆盖：{state.Display} → {from}");
    }

    /// <summary>透明度独立提交：文本非空设 alpha（0~1），空 = 清除 alpha（来源不变）。</summary>
    private void CommitAlpha(ConfigRowState state)
    {
        if (_session == null || state.AlphaBox == null) return;
        var text = state.AlphaBox.Text?.Trim();
        double? alpha = null;
        if (!string.IsNullOrWhiteSpace(text))
        {
            if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var a) || a < 0 || a > 1)
            {
                StatusText.Text = "透明度须为 0~1";
                return;
            }
            alpha = a;
        }
        var from = _session.Overrides.Overrides.TryGetValue(state.FullKey, out var e)
            ? e.From
            : (_session.Current?.Semantic.TryGetValue(state.FullKey, out var s) == true ? s.Source : null);
        if (from == null) return;
        _session.Overrides.Overrides[state.FullKey] = new SourceEntry(from, alpha);
        _session.Apply();
        RefreshRowVisuals(state, _session.Current!);
        AfterRowChange(alpha == null ? $"{state.Display}：已清除透明度" : $"{state.Display}：透明度 = {alpha}");
    }

    private void RevertRow(ConfigRowState state)
    {
        if (_session == null) return;
        if (_session.Overrides.Overrides.Remove(state.FullKey))
        {
            _session.Apply();
            RefreshRowVisuals(state, _session.Current!);
            AfterRowChange($"已恢复推导：{state.Display}");
        }
    }

    /// <summary>逐项改动后的轻量同步：更新摘要/组计数/状态文案（不重建面板）。</summary>
    private void AfterRowChange(string message)
    {
        RefreshSummary();
        UpdateConfigSummaryTexts();
        StatusText.Text = message;
    }

    // ==================== 批量改值 ====================

    private void BtnBatchToggle_Click(object? sender, RoutedEventArgs e)
    {
        SetBatchMode(!_batchMode);
    }

    private void BtnBatchExit_Click(object? sender, RoutedEventArgs e)
    {
        SetBatchMode(false);
    }

    private void SetBatchMode(bool on)
    {
        _batchMode = on;
        BtnBatchToggle.Content = on ? "退出批量" : "批量改值";
        BatchBar.IsVisible = on;
        if (!string.IsNullOrEmpty(_currentComponent) && _session?.Current != null)
            BuildConfigPanel(_currentComponent); // 重建以显示/隐藏行首复选框
        RefreshBatchCount();
        StatusText.Text = on
            ? "批量模式：勾选要一起改的行，在下方输入值后点「应用到选中」（同一动作一条撤销）"
            : "已退出批量模式";
    }

    private void RefreshBatchCount()
    {
        var count = _batchChecks.Values.Count(c => c.IsChecked == true);
        BatchSelText.Text = $"已选 {count} 项";
        BatchSelText.Foreground = count > 0 ? AmberText : SecondaryText;
    }

    private void BatchValue_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) BtnBatchApply_Click(null, null!);
    }

    private void BtnBatchApply_Click(object? sender, RoutedEventArgs? e)
    {
        if (_session == null) return;
        var raw = BatchValue.Text?.Trim();
        if (string.IsNullOrWhiteSpace(raw))
        {
            StatusText.Text = "先在批量栏输入要应用的值";
            return;
        }

        var targets = _batchChecks
            .Where(kv => kv.Value.IsChecked == true)
            .Select(kv => kv.Key)
            .ToList();
        if (targets.Count == 0)
        {
            StatusText.Text = "未勾选任何项——点行首复选框选择要一起改的项";
            return;
        }

        // 逐项按键类型解析；任一项非法则整体中止（原子性，避免半批写入）
        var parsed = new List<(string Key, string From)>();
        foreach (var key in targets)
        {
            if (!_rowStates.TryGetValue(key, out var state)) continue;
            if (state.Kind == ConfigValueKind.ReadOnly) continue;
            var from = ParseBatchSource(state.Kind, raw);
            if (from == null)
            {
                StatusText.Text = $"“{state.Display}”不接受“{raw}”——颜色项输 #hex/角色:档，数值项输数字";
                return;
            }
            parsed.Add((key, from));
        }

        if (parsed.Count == 0)
        {
            StatusText.Text = "所选行均不可编辑";
            return;
        }

        foreach (var (key, from) in parsed)
            _session.Overrides.Overrides[key] = new SourceEntry(from, CurrentAlpha(key));

        _session.Apply(); // 一次手势 = 一条撤销
        BatchValue.Text = "";
        StatusText.Text = $"已批量覆盖 {parsed.Count} 项 → {raw}";
        RefreshAll();
        RefreshBatchCount();
    }

    /// <summary>批量输入按行类型解析为来源表达式；不适用返回 null。</summary>
    private string? ParseBatchSource(ConfigValueKind kind, string raw)
    {
        switch (kind)
        {
            case ConfigValueKind.Color:
                if (TryNormalizeHex(raw, out var hex)) return hex;
                if (TryPaletteShortcut(raw, out var pal)) return pal;
                if (raw.StartsWith("palette:", StringComparison.OrdinalIgnoreCase)
                    || raw.StartsWith("oklch:", StringComparison.OrdinalIgnoreCase)
                    || raw.StartsWith("color:", StringComparison.OrdinalIgnoreCase)
                    || raw.StartsWith("brush:", StringComparison.OrdinalIgnoreCase))
                    return raw;
                return null;
            case ConfigValueKind.Number:
                if (double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var num))
                    return $"literal:{num.ToString("0.####", CultureInfo.InvariantCulture)}";
                return null;
            case ConfigValueKind.Thickness:
            case ConfigValueKind.Text:
                return $"literal:{raw}";
            default:
                return null;
        }
    }

    private bool TryPaletteShortcut(string text, out string paletteSource)
    {
        paletteSource = "";
        var parts = text.Split(':', 2);
        if (parts.Length != 2) return false;
        if (Array.FindIndex(PaletteRoles, r => r.Equals(parts[0], StringComparison.OrdinalIgnoreCase)) < 0) return false;
        if (Array.FindIndex(PaletteSteps, s => s.Equals(parts[1], StringComparison.OrdinalIgnoreCase)) < 0) return false;
        paletteSource = $"palette:{parts[0]}:{parts[1]}";
        return true;
    }

    private double? CurrentAlpha(string fullKey)
    {
        if (_session?.Current?.Semantic.TryGetValue(fullKey, out var sr) == true)
            return sr.Alpha;
        return null;
    }

    // ==================== 提交与刷新 ====================

    private void Commit(string message)
    {
        if (_session == null) return;
        _session.Apply();
        RefreshAll();
        StatusText.Text = message;
    }
}
