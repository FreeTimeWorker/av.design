using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Av.Slider.Controls;
using Av.Slider.Events;
using Av.Select;
using Av.Theme.Coloring;
using Av.Theme.Runtime;

namespace AvGallery.Views.ThemeEditor;

/// <summary>
/// 色板微调器（G4.3 ② 高级）：选中角色×档位后，用 L/C/H 三个滑杆微调该档颜色。
/// 落点 = <see cref="ThemeOverrides.PaletteSteps"/>（L2 档级覆盖），写入后走 Compose 即时全库生效；
/// 引用 palette:Role:Step 的键随档位自动联动，下方「影响键」实时反查（SemanticImpact）。
/// 拖动过程只做轻量自刷新；一次拖动结束（ValueCommitted）后整面板重建一次，保证各组件行的推导值文本同步。
/// </summary>
public partial class ThemeEditorView
{
    // ---- 微调器内部状态 ----
    private bool _tunerBuilt;
    private bool _tunerSyncing;
    private string _tunerRole = "Primary";
    private string _tunerStep = "500";
    private readonly Dictionary<string, Border> _tunerCells = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Border> _tunerDots = new(StringComparer.OrdinalIgnoreCase);
    private Select? _tunerRoleSelect;
    private Border? _tunerSelSwatch;
    private TextBox? _tunerHexBox;
    private Button? _tunerRevertBtn;
    private Button? _tunerClearRoleBtn;
    private TextBlock? _tunerImpact;
    private readonly Dictionary<string, (AvSlider Slider, TextBlock Value)> _tunerAxes = new();
    private readonly Dictionary<string, OklchColor> _tunerAxisBase = new();

    // ---- 构建 ----

    private void EnsureTuner()
    {
        if (_tunerBuilt || TunerHost == null) return;
        _tunerBuilt = true;
        TunerHost.Children.Clear();

        // 角色选择
        var roleRow = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = 6 };
        roleRow.Children.Add(new TextBlock
        {
            Text = "角色",
            FontSize = 11,
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = SecondaryText
        });
        var roleSelect = new Select
        {
            ItemsSource = PaletteRoles,
            SelectedItem = _tunerRole,
            IsFilterEnabled = false,
            IsMultiSelect = false,
            VerticalAlignment = VerticalAlignment.Center
        };
        roleSelect.SelectionChanged += (_, _) =>
        {
            if (roleSelect.SelectedItem is string role)
            {
                _tunerRole = role;
                _tunerStep = "500";
                RefreshTunerData();
            }
        };
        Grid.SetColumn(roleSelect, 1);
        roleRow.Children.Add(roleSelect);
        _tunerRoleSelect = roleSelect;
        TunerHost.Children.Add(roleRow);

        // 10 档色条（点击选中档）
        var strip = new WrapPanel { Margin = new Thickness(0, 0, 0, 0) };
        foreach (var step in PaletteSteps)
        {
            var dot = new Border
            {
                Width = 8, Height = 8, CornerRadius = new CornerRadius(4),
                Background = OverrideAccent,
                IsVisible = false,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 1, 1, 0),
                BorderBrush = Brushes.White, BorderThickness = new Thickness(1)
            };
            var label = new TextBlock
            {
                Text = step,
                FontSize = 9,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            var cell = new Border
            {
                Width = 42, Height = 22, Margin = new Thickness(0, 0, 3, 3),
                CornerRadius = new CornerRadius(4),
                BorderThickness = new Thickness(1),
                BorderBrush = new SolidColorBrush(Color.Parse("#33000000")),
                Child = new Grid { Children = { label, dot } }
            };
            cell.PointerPressed += (_, _) =>
            {
                _tunerStep = step;
                RefreshTunerData();
            };
            strip.Children.Add(cell);
            _tunerCells[step] = cell;
            _tunerDots[step] = dot;
        }
        TunerHost.Children.Add(strip);

        // 选中档详情卡
        var detail = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#0A000000")),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(8, 6),
            Child = new StackPanel { Spacing = 4 }
        };
        var detailStack = (StackPanel)detail.Child!;

        // 头行：色块 + hex + 恢复该档
        var head = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = 6 };
        var selSwatch = new Border
        {
            Width = 26, Height = 22, CornerRadius = new CornerRadius(4),
            BorderBrush = new SolidColorBrush(Color.Parse("#33000000")),
            BorderThickness = new Thickness(1),
            VerticalAlignment = VerticalAlignment.Center
        };
        head.Children.Add(selSwatch);
        _tunerSelSwatch = selSwatch;

        var hexBox = new TextBox
        {
            FontFamily = new FontFamily("Consolas"),
            FontSize = 11.5,
            VerticalContentAlignment = VerticalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MinWidth = 90
        };
        ToolTip.SetTip(hexBox, "档位直接色 #hex（回车/失焦生效）");
        Grid.SetColumn(hexBox, 1);
        head.Children.Add(hexBox);
        _tunerHexBox = hexBox;

        var revertBtn = new Button
        {
            Content = "恢复该档",
            FontSize = 10.5,
            Padding = new Thickness(6, 1),
            VerticalAlignment = VerticalAlignment.Center,
            IsVisible = false
        };
        ToolTip.SetTip(revertBtn, "移除该档覆盖，回到推导色");
        Grid.SetColumn(revertBtn, 2);
        head.Children.Add(revertBtn);
        _tunerRevertBtn = revertBtn;
        detailStack.Children.Add(head);

        hexBox.KeyDown += (_, e) => { if (e.Key == Key.Enter) TunerCommitHex(); };
        hexBox.LostFocus += (_, _) => TunerCommitHex();
        revertBtn.Click += (_, _) => TunerRevertStep();

        // L/C/H 三轴滑杆
        _tunerAxes.Clear();
        AddTunerAxis(detailStack, "L", "明度 L（0~1）", 0.02, 0.98, 0.001, "L");
        AddTunerAxis(detailStack, "C", "色度 C（0~0.4）", 0.0, 0.4, 0.001, "C");
        AddTunerAxis(detailStack, "H", "色相 H（0~360°）", 0.0, 359.0, 1.0, "H");

        detailStack.Children.Add(new TextBlock
        {
            Text = "拖动滑杆只调当前档这一个通道，其余两通道保持不变；拖动即写入档覆盖并全库即时生效。",
            FontSize = 10,
            Foreground = SecondaryText,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 14
        });

        // 影响反查
        var impact = new TextBlock
        {
            FontSize = 10.5,
            Foreground = SecondaryText,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 15
        };
        detailStack.Children.Add(impact);
        _tunerImpact = impact;

        var clearRole = new Button
        {
            Content = "移除该角色全部档级覆盖",
            FontSize = 10.5,
            Padding = new Thickness(6, 1),
            HorizontalAlignment = HorizontalAlignment.Left,
            IsVisible = false
        };
        clearRole.Click += (_, _) => TunerClearRole();
        detailStack.Children.Add(clearRole);
        _tunerClearRoleBtn = clearRole;

        TunerHost.Children.Add(detail);
        RefreshTunerData();
    }

    private void AddTunerAxis(StackPanel parent, string key, string tooltip, double min, double max, double step, string format)
    {
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("40,*,46"), ColumnSpacing = 6 };
        var label = new TextBlock
        {
            Text = key,
            FontSize = 11.5,
            FontWeight = FontWeight.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        ToolTip.SetTip(label, tooltip);
        row.Children.Add(label);

        var slider = new AvSlider
        {
            Min = min, Max = max, Step = step,
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(slider, 1);
        row.Children.Add(slider);

        var value = new TextBlock
        {
            FontSize = 11,
            FontFamily = new FontFamily("Consolas"),
            VerticalAlignment = VerticalAlignment.Center,
            TextAlignment = TextAlignment.Right
        };
        Grid.SetColumn(value, 2);
        row.Children.Add(value);

        var axisKey = key;
        slider.ValueChanged += (_, e) =>
        {
            if (_tunerSyncing) return;
            value.Text = e.NewValue.ToString(format == "H" ? "0" : "0.###", CultureInfo.InvariantCulture);
            TunerApplyAxis(axisKey, e.NewValue);
        };
        slider.ValueCommitted += (_, _) => TunerGestureEnd();

        parent.Children.Add(row);
        _tunerAxes[axisKey] = (slider, value);
        _tunerAxisBase[axisKey] = new OklchColor(0.5, 0.05, 0); // 占位，RefreshTunerData 覆盖
    }

    // ---- 数据刷新（不重建结构，拖拽安全）----

    private void RefreshTunerData()
    {
        if (!_tunerBuilt || _session?.Current == null) return;
        var theme = _session.Current;
        if (!theme.Palettes.TryGetValue(_tunerRole, out var palette) ||
            !palette.TryGetValue(_tunerStep, out var oklch))
            return;

        var overrides = _session.Overrides.PaletteSteps;
        var roleOverridden = overrides.TryGetValue(_tunerRole, out var roleSteps);
        var isOverride = roleOverridden && roleSteps!.ContainsKey(_tunerStep);

        // 10 档色条
        foreach (var step in PaletteSteps)
        {
            if (!_tunerCells.TryGetValue(step, out var cell)) continue;
            var color = palette[step].ToRgb();
            cell.Background = new SolidColorBrush(color);
            cell.BorderThickness = step == _tunerStep ? new Thickness(2) : new Thickness(1);
            cell.BorderBrush = step == _tunerStep
                ? OverrideAccent
                : new SolidColorBrush(Color.Parse("#33000000"));
            if (cell.Child is Grid g && g.Children.Count > 0 && g.Children[0] is TextBlock tb)
            {
                tb.Foreground = IsLight(color) ? Brushes.Black : Brushes.White;
                tb.FontWeight = step == _tunerStep ? FontWeight.Bold : FontWeight.Normal;
            }
            if (_tunerDots.TryGetValue(step, out var dot))
                dot.IsVisible = roleOverridden && roleSteps!.ContainsKey(step);
            ToolTip.SetTip(cell, $"{_tunerRole}·{step}\n#{color.R:X2}{color.G:X2}{color.B:X2}" +
                                 (roleOverridden && roleSteps!.ContainsKey(step) ? "\n（已覆盖）" : ""));
        }

        // 选中档详情
        var selRgb = oklch.ToRgb();
        var hex = $"#{selRgb.R:X2}{selRgb.G:X2}{selRgb.B:X2}";
        _tunerSelSwatch!.Background = new SolidColorBrush(Color.Parse(hex));
        _tunerHexBox!.Text = hex;
        _tunerRevertBtn!.IsVisible = isOverride;
        _tunerClearRoleBtn!.IsVisible = roleOverridden && roleSteps!.Count > 0;

        // 三轴同步（静默，不触发写覆盖）
        var rgb = oklch.ToRgb();
        var axisBase = OklchColor.FromRgb(rgb);
        _tunerAxisBase["L"] = axisBase;
        _tunerAxisBase["C"] = axisBase;
        _tunerAxisBase["H"] = axisBase;
        _tunerSyncing = true;
        try
        {
            _tunerAxes["L"].Slider.Value = axisBase.L;
            _tunerAxes["L"].Value.Text = axisBase.L.ToString("0.###", CultureInfo.InvariantCulture);
            _tunerAxes["C"].Slider.Value = axisBase.C;
            _tunerAxes["C"].Value.Text = axisBase.C.ToString("0.###", CultureInfo.InvariantCulture);
            _tunerAxes["H"].Slider.Value = axisBase.H;
            _tunerAxes["H"].Value.Text = axisBase.H.ToString("0", CultureInfo.InvariantCulture);
        }
        finally { _tunerSyncing = false; }

        // 影响反查（SemanticImpact）
        var users = SemanticImpact.FindByPalette(theme, _tunerRole, _tunerStep);
        if (users.Count == 0)
        {
            _tunerImpact!.Text = "当前无组件键引用该档。";
        }
        else
        {
            var snippet = string.Join("、", users.Take(8));
            var more = users.Count > 8 ? $" 等 {users.Count} 个" : $"（共 {users.Count} 个）";
            _tunerImpact!.Text = $"改此档影响 {users.Count} 个键：{snippet}{more}";
            ToolTip.SetTip(_tunerImpact, string.Join("\n", users));
        }
    }

    private static bool IsLight(Color c)
        => (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255.0 > 0.62;

    // ---- 交互 ----

    private void TunerApplyAxis(string axisKey, double value)
    {
        if (_session?.Current == null || !_tunerAxisBase.TryGetValue(axisKey, out var baseColor))
            return;
        double l = baseColor.L, c = baseColor.C, h = baseColor.H;
        switch (axisKey)
        {
            case "L": l = Clamp(value, 0.02, 0.98); break;
            case "C": c = Clamp(value, 0.0, 0.4); break;
            case "H": h = NormalizeHue(value); break;
        }
        var okl = new OklchColor(l, c, h);
        var rgb = okl.ToRgb();
        var hex = $"#{rgb.R:X2}{rgb.G:X2}{rgb.B:X2}";
        if (!_session.Overrides.PaletteSteps.TryGetValue(_tunerRole, out var steps))
            _session.Overrides.PaletteSteps[_tunerRole] = steps = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        steps[_tunerStep] = hex;
        _session.Apply(); // 连拍 350ms 合并为一条撤销
        TunerLightRefresh(hex);
        StatusText.Text = $"已调 {_tunerRole}·{_tunerStep} {axisKey}={value.ToString(axisKey == "H" ? "0" : "0.###", CultureInfo.InvariantCulture)}";
    }

    /// <summary>拖拽中的轻量自刷新（不重建面板/配置行）。</summary>
    private void TunerLightRefresh(string hex)
    {
        _tunerSelSwatch!.Background = new SolidColorBrush(Color.Parse(hex));
        _tunerHexBox!.Text = hex;
        _tunerRevertBtn!.IsVisible = true;
        _tunerClearRoleBtn!.IsVisible = true;
        if (_tunerDots.TryGetValue(_tunerStep, out var dot)) dot.IsVisible = true;
        // 当前档色条同步
        if (_tunerCells.TryGetValue(_tunerStep, out var cell))
        {
            cell.Background = new SolidColorBrush(Color.Parse(hex));
            if (cell.Child is Grid g && g.Children.Count > 0 && g.Children[0] is TextBlock tb)
                tb.Foreground = IsLight(Color.Parse(hex)) ? Brushes.Black : Brushes.White;
        }
        RefreshSummary();
    }

    /// <summary>一次拖动/提交结束后整面板重建一次，让组件配置行文本与推导值同步。</summary>
    private void TunerGestureEnd()
    {
        if (_session == null) return;
        RefreshAll();
    }

    private void TunerCommitHex()
    {
        if (_session?.Current == null || _tunerHexBox == null) return;
        var text = _tunerHexBox.Text?.Trim();
        if (string.IsNullOrWhiteSpace(text)) return;
        if (!TryNormalizeHex(text, out var norm))
        {
            StatusText.Text = $"无效颜色：{text}";
            RefreshTunerData();
            return;
        }
        if (!_session.Overrides.PaletteSteps.TryGetValue(_tunerRole, out var steps))
            _session.Overrides.PaletteSteps[_tunerRole] = steps = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        steps[_tunerStep] = norm;
        _session.Apply();
        StatusText.Text = $"已覆盖 {_tunerRole}·{_tunerStep} = {norm}";
        RefreshAll();
    }

    private void TunerRevertStep()
    {
        if (_session?.Current == null) return;
        var removed = false;
        if (_session.Overrides.PaletteSteps.TryGetValue(_tunerRole, out var steps) && steps.Remove(_tunerStep))
        {
            if (steps.Count == 0) _session.Overrides.PaletteSteps.Remove(_tunerRole);
            removed = true;
        }
        if (removed)
        {
            _session.Apply();
            StatusText.Text = $"已恢复推导：{_tunerRole}·{_tunerStep}";
        }
        RefreshAll();
    }

    private void TunerClearRole()
    {
        if (_session?.Current == null) return;
        if (_session.Overrides.PaletteSteps.Remove(_tunerRole))
        {
            _session.Apply();
            StatusText.Text = $"已移除 {_tunerRole} 全部档级覆盖";
        }
        RefreshAll();
    }

    private static double Clamp(double v, double min, double max)
        => v < min ? min : v > max ? max : v;

    private static double NormalizeHue(double h)
    {
        h %= 360.0;
        if (h < 0) h += 360.0;
        return h;
    }
}
