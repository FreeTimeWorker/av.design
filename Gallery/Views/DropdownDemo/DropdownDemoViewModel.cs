using System;
using System.Collections.Generic;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Avalonia.Styling;
using Av.Animation;
using Av.Dropdown.Controls;
using Av.Dropdown.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
// Gallery 开启 ImplicitUsings（隐式 using System.IO），Path 与 Shapes.Path 同名，这里显式选中图形 Path。
using Path = Avalonia.Controls.Shapes.Path;

namespace AvGallery.Views.DropdownDemo;

/// <summary>
/// 数据驱动菜单项（实现 IMenuItem）：IsChecked 可写 + INPC，支持勾选写回与动态禁用（见 Av.Dropdown.md §12）。
/// </summary>
public partial class DemoMenuItem : ObservableObject, IMenuItem
{
    [ObservableProperty]
    private object? _header;

    [ObservableProperty]
    private object? _icon;

    [ObservableProperty]
    private ICommand? _command;

    [ObservableProperty]
    private object? _commandParameter;

    [ObservableProperty]
    private bool _isEnabled = true;

    [ObservableProperty]
    private bool _isSeparator;

    [ObservableProperty]
    private bool? _isChecked;

    [ObservableProperty]
    private string? _inputGestureText;

    [ObservableProperty]
    private string? _groupName;

    [ObservableProperty]
    private IEnumerable<IMenuItem>? _children;

    /// <summary>构造数据菜单项（便捷构造）。</summary>
    public DemoMenuItem(object? header, ICommand? command = null, string? groupName = null,
        bool? isChecked = null, string? gesture = null, IEnumerable<IMenuItem>? children = null,
        object? icon = null, bool isEnabled = true)
    {
        _header = header;
        _command = command;
        _groupName = groupName;
        _isChecked = isChecked;
        _inputGestureText = gesture;
        _children = children;
        _icon = icon;
        _isEnabled = isEnabled;
    }
}

public partial class DropdownDemoViewModel : ObservableObject
{
    private readonly Services.NavigationService? _navigationService;

    public DropdownDemoViewModel() { }

    public DropdownDemoViewModel(Services.NavigationService navigationService)
    {
        _navigationService = navigationService;
        _isDarkTheme = Application.Current?.ActualThemeVariant == ThemeVariant.Dark;
        BuildMenus();
    }

    #region 区 1：基础用法（AvMenuItem 直接使用）

    /// <summary>简单文本菜单（Content 触发器 + ItemsSource + 点击切换 + 选择后关闭）。
    /// 注意：AvMenuItem 是 Control 数据项，ItemsControl 直接以其自身作为容器——同一实例不可被多个 AvDropdown 共享（同时打开会抛 "already has a visual parent"）。
    /// 区 2/区 3 使用独立实例或非 Control 数据（见下）。</summary>
    public IReadOnlyList<AvMenuItem> SimpleMenu { get; } = BuildSimpleMenu();

    /// <summary>区 2 点击触发用（独立实例，避免与区 1 同时打开冲突）。</summary>
    public IReadOnlyList<AvMenuItem> SimpleMenuClick { get; } = BuildSimpleMenu();

    /// <summary>区 2 悬停触发用（独立实例）。</summary>
    public IReadOnlyList<AvMenuItem> SimpleMenuHover { get; } = BuildSimpleMenu();

    /// <summary>区 3 Placement 演示用：非 Control 数据（DemoMenuItem）——容器由默认模板新建，实例本身不挂视觉树，跨 Dropdown 共享安全。</summary>
    public IReadOnlyList<DemoMenuItem> PlacementMenu { get; } = new List<DemoMenuItem>
    {
        new("菜单项 A"),
        new("菜单项 B"),
        new("菜单项 C"),
    };

    private static IReadOnlyList<AvMenuItem> BuildSimpleMenu() => new List<AvMenuItem>
    {
        new() { Header = "新建文件" },
        new() { Header = "打开文件…" },
        new() { Header = "保存文件" },
        new() { Header = "另存为…" },
    };

    #endregion

    #region 区 4：复杂菜单（图标 + 快捷键 + 禁用 + 分隔线 + 分组头）

    private static Path BuildIcon(string data)
        => new()
        {
            Data = StreamGeometry.Parse(data),
            Stroke = ResolveBrush("Av.Brush.Text.Secondary"),
            StrokeThickness = 1.5,
            StrokeJoin = PenLineJoin.Round,
            Stretch = Stretch.Uniform,
        };

    /// <summary>从当前主题解析语义画刷，避免在演示数据里写死颜色。</summary>
    private static IBrush ResolveBrush(string key)
    {
        if (Application.Current is { } app
            && app.TryFindResource(key, out var value)
            && value is IBrush brush)
        {
            return brush;
        }

        return new SolidColorBrush(default(Color));
    }

    /// <summary>从当前主题解析语义颜色。</summary>
    private static Color ResolveColor(string key)
        => ResolveBrush(key) is ISolidColorBrush solid ? solid.Color : default;

    /// <summary>复杂菜单：图标 + InputGestureText + 禁用项 + 分隔线 + GroupName 分组头。</summary>
    public IReadOnlyList<AvMenuItem> ComplexMenu { get; } = new List<AvMenuItem>
    {
        new() { Header = "新建", Icon = BuildIcon("M 3 3 H 13 V 13 H 3 Z M 8 5 V 11 M 5 8 H 11"), InputGestureText = "Ctrl+N" },
        new() { Header = "打开", Icon = BuildIcon("M 3 5 H 7 L 9 7 H 13 V 12 H 3 Z"), InputGestureText = "Ctrl+O" },
        new() { Header = "保存", Icon = BuildIcon("M 3 3 H 11 L 13 5 V 13 H 3 Z M 3 3 V 13 M 5 13 V 9 H 11 V 13 M 5 3 V 6 H 9 V 3"), InputGestureText = "Ctrl+S" },
        new AvMenuItem { IsSeparator = true },
        new() { Header = "撤销", IsEnabled = false, InputGestureText = "Ctrl+Z" },
        new() { Header = "重做", IsEnabled = false, InputGestureText = "Ctrl+Y" },
        new AvMenuItem { IsSeparator = true },
        new() { Header = "显示状态栏", IsChecked = true, GroupName = "视图" },
        new() { Header = "显示工具栏", IsChecked = true, GroupName = "视图" },
        new() { Header = "全屏显示", IsChecked = false, GroupName = "视图" },
    };

    #endregion

    #region 区 5：子菜单嵌套（2~3 层 Children 递归）

    /// <summary>子菜单嵌套：导出 ▸ 图片 ▸ PNG / JPG（3 层）。</summary>
    public IReadOnlyList<IMenuItem> NestedMenu { get; private set; } = Array.Empty<IMenuItem>();

    #endregion

    #region 区 6：数据绑定模式（IMenuItem + RelayCommand + 动态禁用 + 勾选/单选组）

    /// <summary>数据驱动菜单：命令 + CanExecute 动态禁用 + 勾选组（互斥单选）。</summary>
    public IReadOnlyList<IMenuItem> DataMenu { get; private set; } = Array.Empty<IMenuItem>();

    /// <summary>附加属性模式菜单（区 8）。</summary>
    public IReadOnlyList<IMenuItem> MoreMenu { get; private set; } = Array.Empty<IMenuItem>();

    [ObservableProperty]
    private int _copyCount;

    [ObservableProperty]
    private bool _pasteCanExecute;

    [RelayCommand]
    private void Copy()
    {
        CopyCount++;
        LastAction = $"已执行「复制」（第 {CopyCount} 次）";
    }

    [RelayCommand(CanExecute = nameof(CanPaste))]
    private void Paste()
    {
        LastAction = "已执行「粘贴」";
    }

    private bool CanPaste() => PasteCanExecute;

    partial void OnPasteCanExecuteChanged(bool value)
    {
        if (!value) return;
        LastAction = "粘贴已启用（CanExecute → true）";
    }

    [RelayCommand]
    private void Export()
    {
        LastAction = "已执行「导出」";
    }

    [ObservableProperty]
    private string _lastAction = "点击菜单项查看执行结果…";

    private void BuildMenus()
    {
        NestedMenu = new List<IMenuItem>
        {
            new DemoMenuItem("新建文件", command: null, gesture: "Ctrl+N"),
            new DemoMenuItem("打开文件…", gesture: "Ctrl+O"),
            new DemoMenuItem("最近使用"),
            new DemoMenuItem("导出 ▸", children: new List<IMenuItem>
            {
                new DemoMenuItem("图片 ▸", children: new List<IMenuItem>
                {
                    new DemoMenuItem("PNG 格式", command: ExportCommand),
                    new DemoMenuItem("JPG 格式", command: ExportCommand),
                    new DemoMenuItem("SVG 格式", command: ExportCommand),
                }),
                new DemoMenuItem("PDF 文档", command: ExportCommand),
                new DemoMenuItem("Excel 表格", command: ExportCommand),
            }),
            new DemoMenuItem("退出应用", command: ExportCommand),
        };

        DataMenu = new List<IMenuItem>
        {
            new DemoMenuItem("复制", CopyCommand, gesture: "Ctrl+C"),
            new DemoMenuItem("粘贴", PasteCommand, gesture: "Ctrl+V"),
            new DemoMenuItem("剪切", CopyCommand, gesture: "Ctrl+X"),
            new AvMenuItem { IsSeparator = true },
            new DemoMenuItem("粗体", groupName: "格式", isChecked: false),
            new DemoMenuItem("斜体", groupName: "格式", isChecked: true),
            new DemoMenuItem("下划线", groupName: "格式", isChecked: false),
            new AvMenuItem { IsSeparator = true },
            new DemoMenuItem("左对齐", groupName: "对齐", isChecked: true),
            new DemoMenuItem("居中", groupName: "对齐", isChecked: false),
            new DemoMenuItem("右对齐", groupName: "对齐", isChecked: false),
        };

        MoreMenu = new List<IMenuItem>
        {
            new DemoMenuItem("编辑", CopyCommand),
            new DemoMenuItem("查看", CopyCommand),
            new DemoMenuItem("设置", CopyCommand),
            new AvMenuItem { IsSeparator = true },
            new DemoMenuItem("帮助", CopyCommand, isEnabled: false),
        };
    }

    #endregion

    #region 区 7：自定义 ItemTemplate（非 IMenuItem 对象）

    /// <summary>自定义模板菜单数据（带颜色圆点 + 多行标题）。</summary>
    public IReadOnlyList<DemoColorItem> ColorMenu { get; } = new List<DemoColorItem>
    {
        new("默认主题", ResolveColor("Av.Brush.Primary.500")),
        new("深色主题", ResolveColor("Av.Brush.Neutral.800")),
        new("高对比度", ResolveColor("Av.Brush.Warning.500")),
    };

    [ObservableProperty]
    private string _clickedItem = "（未点击）";

    public void OnColorItemClicked(DemoColorItem item)
    {
        ClickedItem = $"已点击：{item.Name}";
    }

    #endregion

    #region 区 8：附加属性模式（外部 Button + AvDropdown.Menu / IsOpen 绑定）

    [ObservableProperty]
    private bool _isMoreOpen;

    #endregion

    #region 区 10：主题切换（Light/Dark + ReducedMotion）

    [ObservableProperty]
    private bool _isDarkTheme;

    [ObservableProperty]
    private bool _isReducedMotion;

    [RelayCommand]
    private void ToggleTheme()
    {
        if (Application.Current is null) return;
        IsDarkTheme = !IsDarkTheme;
        Application.Current.RequestedThemeVariant = IsDarkTheme ? ThemeVariant.Dark : ThemeVariant.Light;
    }

    partial void OnIsReducedMotionChanged(bool value)
    {
        // ReducedMotion：MotionScale=0 禁用全部动画（瞬时开合）
        AnimationBootstrap.SetMotionScale(value ? 0 : 1);
    }

    #endregion
}

/// <summary>自定义 ItemTemplate 演示数据：实现 IMenuItem（容器级激活后经 ItemClicked 携带数据）。</summary>
public sealed class DemoColorItem : IMenuItem
{
    public DemoColorItem(string name, Color color)
    {
        Name = name;
        Color = color;
    }

    /// <summary>主题名称（作为菜单项标题）。</summary>
    public string Name { get; }

    /// <summary>圆点颜色。</summary>
    public Color Color { get; }

    object? IMenuItem.Header => Name;
    object? IMenuItem.Icon => null;
    ICommand? IMenuItem.Command => null;
    object? IMenuItem.CommandParameter => null;
    bool IMenuItem.IsEnabled => true;
    bool IMenuItem.IsSeparator => false;
    bool? IMenuItem.IsChecked => null;
    string? IMenuItem.InputGestureText => null;
    string? IMenuItem.GroupName => null;
    IEnumerable<IMenuItem>? IMenuItem.Children => null;
}
