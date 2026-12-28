using Avalonia.Media;
using Avalonia.Styling;
using Av.NavMenu.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AvGallery.RouteConfig;
using AvGallery.Services;
using System;
using System.Collections.Generic;
using System.Windows.Input;

namespace AvGallery.Views.Shared;

/// <summary>
/// 组件库案例展示应用的主壳视图模型：
/// 1) AvNavMenu 数据 = 全部 Demo 页面按功能分类（叶子 Key 即路由，直接驱动 NavigationService）；
/// 2) 顶栏全局主题：深色/浅色开关 + 主题主色板（参考 PlotInfoImport 的换色交互）。
/// </summary>
public partial class AppShellViewModel : ObservableObject
{
    private readonly NavigationService _navigationService;
    private readonly ThemeService _themeService;
    private readonly List<string> _leafRoutes = new();
    private readonly List<IHierarchicalMenuItem> _allMenuItems = new();
    private bool _themeBusy;

    [ObservableProperty]
    private object? _currentContent;

    [ObservableProperty]
    private bool _isDark;

    /// <summary>当前选中菜单键（叶子 Key = 路由字符串，随导航双向同步）。</summary>
    [ObservableProperty]
    private string? _selectedKey;

    /// <summary>侧边导航是否折叠为图标条（与 AvNavMenu.IsCollapsed 双向绑定）。</summary>
    [ObservableProperty]
    private bool _isNavCollapsed;

    /// <summary>
    /// 侧栏列宽：导航展开 = 菜单宽 240 + ScrollViewer 内边距 16；折叠 = 折叠宽 64 + 16。
    /// 导航折叠时列宽同步收窄，右侧内容区自动撑满（§13.3 壳集成推荐模式）。
    /// </summary>
    public double SidebarWidth => (IsNavCollapsed ? CollapsedMenuWidth : ExpandedMenuWidth) + SidebarPadding;

    private const double SidebarPadding = 16; // ScrollViewer Padding 8,10 → 左右各 8
    private const double ExpandedMenuWidth = 240;  // 令牌 Av.Double.NavMenu.Width
    private const double CollapsedMenuWidth = 64;  // 令牌 Av.Double.NavMenu.CollapsedWidth

    partial void OnIsNavCollapsedChanged(bool value) => OnPropertyChanged(nameof(SidebarWidth));

    /// <summary>侧边栏菜单树（随搜索过滤变化，叶子 Tag/Key 为路由）。</summary>
    [ObservableProperty]
    private IReadOnlyList<IHierarchicalMenuItem> _menuItems = Array.Empty<IHierarchicalMenuItem>();

    /// <summary>组件搜索关键字（为空时展示完整菜单）。</summary>
    [ObservableProperty]
    private string? _searchText;

    /// <summary>初始展开的分类键集合（默认全展开，一次看全组件清单）。</summary>
    public IReadOnlySet<string> OpenKeys { get; }

    /// <summary>顶栏主题色板。选中后经 ThemeService.SetPrimaryColor 重建整棵主题。</summary>
    public IReadOnlyList<ThemeColorOption> ThemeColors { get; }

    public AppShellViewModel(NavigationService navigationService, ThemeService themeService)
    {
        _navigationService = navigationService;
        _themeService = themeService;

        var (menu, leafRoutes) = BuildMenu();
        _allMenuItems.AddRange(menu);
        MenuItems = menu;
        _leafRoutes.AddRange(leafRoutes);
        OpenKeys = new HashSet<string>(_categoryKeys);

        ThemeColors = BuildThemeColors();

        _navigationService.Navigated += OnNavigated;
        _themeService.ThemeChanged += OnThemeChanged;

        IsDark = _themeService.IsDarkTheme;

        // 启动直接落在第一个组件 Demo（基础组件 → Button）
        if (_leafRoutes.Count > 0)
            _navigationService.NavigateTo(_leafRoutes[0]);
    }

    #region 主题控制

    partial void OnIsDarkChanged(bool value)
    {
        if (_themeBusy) return;
        _themeService.SetTheme(value ? ThemeVariant.Dark : ThemeVariant.Light);
    }

    private void OnThemeChanged(ThemeVariant theme)
    {
        // 外部（组件 Demo 自带切换钮等）改主题时同步开关状态
        _themeBusy = true;
        IsDark = theme == ThemeVariant.Dark;
        _themeBusy = false;
    }

    [RelayCommand]
    private void ApplyColor(ThemeColorOption? option)
    {
        if (option is null) return;
        foreach (var item in ThemeColors)
            item.IsSelected = ReferenceEquals(item, option);
        _themeService.SetPrimaryColor(option.Color);
    }

    partial void OnSearchTextChanged(string? value)
    {
        var query = value?.Trim();
        MenuItems = string.IsNullOrEmpty(query)
            ? _allMenuItems.ToList()
            : FilterMenu(_allMenuItems, query);
    }

    private static List<IHierarchicalMenuItem> FilterMenu(IReadOnlyList<IHierarchicalMenuItem> source, string query)
    {
        var result = new List<IHierarchicalMenuItem>();
        foreach (var item in source)
        {
            if (item.Children is { Count: > 0 })
            {
                var children = FilterMenu(item.Children, query);
                if (children.Count > 0)
                    result.Add(new NavMenuItem(item.Key, item.Title, children) { Icon = item.Icon });
            }
            else if ((item.Title?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false)
                     || item.Key.Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                result.Add(item);
            }
        }
        return result;
    }

    private IReadOnlyList<ThemeColorOption> BuildThemeColors()
    {
        // 与 PlotInfoImport 顶栏同款色板（靛蓝/翠绿/紫罗兰/琥珀/朱红/青碧）
        var command = ApplyColorCommand;
        return new[]
        {
            new ThemeColorOption { Name = "靛蓝", Color = Color.Parse("#3B82F6"), Brush = new SolidColorBrush(Color.Parse("#3B82F6")), SelectCommand = command, IsSelected = true },
            new ThemeColorOption { Name = "翠绿", Color = Color.Parse("#10B981"), Brush = new SolidColorBrush(Color.Parse("#10B981")), SelectCommand = command },
            new ThemeColorOption { Name = "紫罗兰", Color = Color.Parse("#8B5CF6"), Brush = new SolidColorBrush(Color.Parse("#8B5CF6")), SelectCommand = command },
            new ThemeColorOption { Name = "琥珀", Color = Color.Parse("#F59E0B"), Brush = new SolidColorBrush(Color.Parse("#F59E0B")), SelectCommand = command },
            new ThemeColorOption { Name = "朱红", Color = Color.Parse("#EF4444"), Brush = new SolidColorBrush(Color.Parse("#EF4444")), SelectCommand = command },
            new ThemeColorOption { Name = "青碧", Color = Color.Parse("#14B8A6"), Brush = new SolidColorBrush(Color.Parse("#14B8A6")), SelectCommand = command },
        };
    }

    #endregion

    #region 导航

    partial void OnSelectedKeyChanged(string? value)
    {
        if (string.IsNullOrEmpty(value)) return;
        _navigationService.NavigateTo(value);
    }

    private void OnNavigated(object? viewModel)
    {
        CurrentContent = viewModel;
        SyncNavSelection(viewModel);
    }

    /// <summary>把当前内容对应的路由同步回侧边栏选中态（含 Demo 内互相跳转、返回等场景）。</summary>
    private void SyncNavSelection(object? viewModel)
    {
        string? matched = null;
        foreach (var route in _leafRoutes)
        {
            if (ReferenceEquals(_navigationService.GetPage(route), viewModel))
            {
                matched = route;
                break;
            }
        }

        if (matched is not null)
        {
            if (!string.Equals(SelectedKey, matched, StringComparison.Ordinal))
                SelectedKey = matched;
        }
        else if (SelectedKey is not null)
        {
            SelectedKey = null;
        }
    }

    #endregion

    #region 菜单数据

    private static readonly string[] _categoryKeys =
    {
        "cat-basic", "cat-data", "cat-time", "cat-feedback", "cat-nav", "cat-display", "cat-extra"
    };

    // 分类项：(路由, 展示文案)。叶子 Key = 路由常量。
    private static readonly (string Route, string Label)[] BasicItems =
    {
        (Routes.ButtonDemo, "Button 按钮"),
        (Routes.CheckBoxDemo, "CheckBox 复选"),
        (Routes.RadioButtonDemo, "RadioButton 单选"),
        (Routes.SwitchDemo, "Switch 开关"),
        (Routes.TextBoxDemo, "TextBox 输入"),
        (Routes.NumberInputDemo, "NumberInput 数值"),
        (Routes.SliderDemo, "Slider 滑块"),
    };

    private static readonly (string Route, string Label)[] DataItems =
    {
        (Routes.SelectDemo, "Select 选择"),
        (Routes.SelectTableDemo, "SelectTable 下拉表格"),
        (Routes.SelectTreeDemo, "SelectTree 下拉树"),
        (Routes.DataGridDemo, "DataGrid 表格"),
        (Routes.PaginationDemo, "Pagination 分页"),
        (Routes.TreeDemo, "Tree 树形"),
        (Routes.TreeTestPage, "Tree 选择模式"),
        (Routes.FormItemDemo, "FormItem 表单项"),
        (Routes.NewFormDemo, "Form 表单"),
    };

    private static readonly (string Route, string Label)[] TimeItems =
    {
        (Routes.DatePickerDemo, "DatePicker 日期"),
        (Routes.TimePickerDemo, "TimePicker 时间"),
        (Routes.DateTimePickerDemo, "DateTimePicker 日期时间"),
        (Routes.DateRangePickerDemo, "DateRangePicker 日期范围"),
    };

    private static readonly (string Route, string Label)[] FeedbackItems =
    {
        (Routes.TooltipDemo, "Tooltip 提示"),
        (Routes.ToastDemo, "Toast 轻提示"),
        (Routes.DialogDemo, "Dialog 对话框"),
        (Routes.DrawerDemo, "Drawer 抽屉"),
        (Routes.ProgressDemo, "Progress 进度条"),
        (Routes.SkeletonDemo, "Skeleton 骨架屏"),
        (Routes.EmptyDemo, "Empty 空状态"),
        (Routes.LoadingDemo, "Loading 加载"),
        (Routes.NotificationDemo, "Notification 通知"),
    };

    private static readonly (string Route, string Label)[] NavItems =
    {
        (Routes.DropdownDemo, "Dropdown 下拉菜单"),
        (Routes.NavMenuDemo, "NavMenu 导航菜单"),
        (Routes.TopMenuDemo, "TopMenu 顶栏菜单"),
        (Routes.TabsDemo, "Tabs 标签页"),
        (Routes.BreadcrumbDemo, "Breadcrumb 面包屑"),
        (Routes.StepsDemo, "Steps 步骤条"),
    };

    private static readonly (string Route, string Label)[] DisplayItems =
    {
        (Routes.CardDemo, "Card 卡片"),
        (Routes.MarkerDemo, "Tag/Badge/Avatar"),
        (Routes.DividerDemo, "Divider 分割线"),
        (Routes.SpaceDemo, "Space 间距"),
        (Routes.AlertDemo, "Alert/Result 反馈块"),
    };

    private static readonly (string Route, string Label)[] ExtraItems =
    {
        (Routes.ThemeEditorDemo, "ThemeEditor 主题编辑器"),
        (Routes.AnimationDemo, "Animation 动画"),
        (Routes.ThemeDemo, "Theme 实验台"),
    };

    private static (IReadOnlyList<IHierarchicalMenuItem> Menu, List<string> LeafRoutes) BuildMenu()
    {
        var categories = new[]
        {
            ("cat-basic", "基础组件", "CategoryBasic", BasicItems),
            ("cat-data", "数据与表单", "CategoryData", DataItems),
            ("cat-time", "时间选择", "CategoryTime", TimeItems),
            ("cat-feedback", "反馈组件", "CategoryFeedback", FeedbackItems),
            ("cat-nav", "导航组件", "CategoryNav", NavItems),
            ("cat-display", "展示组件", "CategoryDisplay", DisplayItems),
            ("cat-extra", "主题与动画", "CategoryTheme", ExtraItems),
        };

        var menu = new List<IHierarchicalMenuItem>(categories.Length);
        var routes = new List<string>();
        foreach (var (key, title, icon, items) in categories)
        {
            var children = new List<IHierarchicalMenuItem>(items.Length);
            foreach (var (route, label) in items)
            {
                children.Add(new NavMenuItem(route, label));
                routes.Add(route);
            }
            menu.Add(new NavMenuItem(key, title, children) { Icon = icon });
        }
        return (menu, routes);
    }

    #endregion
}

/// <summary>
/// 主题色板数据项。Brush 供色块显示，SelectCommand 点击后经壳 VM 应用主色。
/// </summary>
public partial class ThemeColorOption : ObservableObject
{
    /// <summary>是否为当前选中的主题色。</summary>
    [ObservableProperty]
    private bool _isSelected;

    /// <summary>色板名称（Tooltip 提示用）。</summary>
    public required string Name { get; init; }

    /// <summary>主色值。</summary>
    public required Color Color { get; init; }

    /// <summary>色块画刷。</summary>
    public required IBrush Brush { get; init; }

    /// <summary>点击执行命令。</summary>
    public required ICommand SelectCommand { get; init; }
}
