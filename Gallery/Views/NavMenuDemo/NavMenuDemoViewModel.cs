using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;
using Av.NavMenu.Enums;
using Av.NavMenu.Events;
using Av.NavMenu.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AvGallery.RouteConfig;

namespace AvGallery.Views.NavMenuDemo;

/// <summary>
/// NavMenu Demo 视图模型（§18：10 个演示区）。
/// 双构造函数：parameterless（设计器）+ NavigationService（路由集成区 8）。
/// </summary>
public partial class NavMenuDemoViewModel : ObservableObject
{
    private readonly Services.NavigationService? _navigationService;

    public NavMenuDemoViewModel() { }

    public NavMenuDemoViewModel(Services.NavigationService navigationService)
    {
        _navigationService = navigationService;
        _isDarkTheme = Application.Current?.ActualThemeVariant == ThemeVariant.Dark;
        _openKeys = new HashSet<string> { "nav-2" }; // 区 1/4：默认展开
    }

    #region 绑定属性

    /// <summary>区 1 / 4 / 9 共用选中键（BasicMenuItems 树，TwoWay 演示）。</summary>
    [ObservableProperty]
    private string? _selectedKey;

    /// <summary>区 1 / 4 展开集合（BasicMenuItems 树，TwoWay 演示）。</summary>
    [ObservableProperty]
    private IReadOnlySet<string>? _openKeys;

    /// <summary>区 2 默认展开：独立选中键与展开集合（DefaultOpenMenuItems 树，避免跨树写回互相干扰）。</summary>
    [ObservableProperty]
    private string? _defaultSelectedKey;

    /// <summary>区 2 展开集合（初始预展开 "d-2"）。</summary>
    [ObservableProperty]
    private IReadOnlySet<string>? _defaultOpenKeys = new HashSet<string> { "d-2" };

    /// <summary>区 3 折叠态。</summary>
    [ObservableProperty]
    private bool _isCollapsed;

    /// <summary>区 3 折叠宽度。</summary>
    [ObservableProperty]
    private double _collapsedWidth = 56;

    /// <summary>区 2 AutoExpandParent 开关。</summary>
    [ObservableProperty]
    private bool _autoExpandParent = true;

    /// <summary>区 10 菜单模式。</summary>
    [ObservableProperty]
    private NavMenuMode _menuMode = NavMenuMode.Vertical;

    /// <summary>区 9 菜单自身主题模式。</summary>
    [ObservableProperty]
    private NavigationThemeMode _themeMode = NavigationThemeMode.Auto;

    /// <summary>区 9 全局暗色。</summary>
    [ObservableProperty]
    private bool _isDarkTheme;

    /// <summary>区 9 主题模式单选辅助（RadioButton 双向绑定；setter 仅在 true 时生效）。</summary>
    public bool IsThemeModeAuto
    {
        get => ThemeMode == NavigationThemeMode.Auto;
        set { if (value) ThemeMode = NavigationThemeMode.Auto; }
    }

    public bool IsThemeModeLight
    {
        get => ThemeMode == NavigationThemeMode.Light;
        set { if (value) ThemeMode = NavigationThemeMode.Light; }
    }

    public bool IsThemeModeDark
    {
        get => ThemeMode == NavigationThemeMode.Dark;
        set { if (value) ThemeMode = NavigationThemeMode.Dark; }
    }

    partial void OnThemeModeChanged(NavigationThemeMode value)
    {
        OnPropertyChanged(nameof(IsThemeModeAuto));
        OnPropertyChanged(nameof(IsThemeModeLight));
        OnPropertyChanged(nameof(IsThemeModeDark));
    }

    /// <summary>区 4 事件日志。</summary>
    [ObservableProperty]
    private string _eventLog = string.Empty;

    /// <summary>区 8 路由选中键（独立，避免与区 1/4 冲突）。</summary>
    [ObservableProperty]
    private string? _routeSelectedKey;

    #endregion

    #region 菜单数据

    /// <summary>区 1 / 4 / 6：基础多级导航（三层，Inline）。</summary>
    public IReadOnlyList<IHierarchicalMenuItem> BasicMenuItems { get; } = new List<IHierarchicalMenuItem>
    {
        new NavMenuItem("nav-1", "仪表盘", new[]
        {
            new NavMenuItem("nav-1-1", "工作台"),
            new NavMenuItem("nav-1-2", "监控中心"),
        }) { Icon = "◉" },
        new NavMenuItem("nav-2", "系统设置", new[]
        {
            new NavMenuItem("nav-2-1", "个人资料"),
            new NavMenuItem("nav-2-2", "安全中心", new[]
            {
                new NavMenuItem("nav-2-2-1", "密码策略"),
                new NavMenuItem("nav-2-2-2", "双因素认证"),
            }) { Icon = "◆" },
        }) { Icon = "⚙" },
        new NavMenuItem("nav-3", "报表中心", new[]
        {
            new NavMenuItem("nav-3-1", "销售报表"),
            new NavMenuItem("nav-3-2", "库存报表"),
        }) { Icon = "▣" },
        new NavMenuItem("nav-4", "关于") { Icon = "★" },
    };

    /// <summary>区 2：默认展开（openKeys 初始含 "nav-2"）。</summary>
    public IReadOnlyList<IHierarchicalMenuItem> DefaultOpenMenuItems { get; } = new List<IHierarchicalMenuItem>
    {
        new NavMenuItem("d-1", "导航一", new[]
        {
            new NavMenuItem("d-1-1", "子项 1-1"),
            new NavMenuItem("d-1-2", "子项 1-2"),
        }) { Icon = "◉" },
        new NavMenuItem("d-2", "导航二", new[]
        {
            new NavMenuItem("d-2-1", "子项 2-1"),
            new NavMenuItem("d-2-2", "子项 2-2", new[]
            {
                new NavMenuItem("d-2-2-1", "深层节点 2-2-1"),
                new NavMenuItem("d-2-2-2", "深层节点 2-2-2"),
            }) { Icon = "◆" },
        }) { Icon = "⚙" },
        new NavMenuItem("d-3", "导航三") { Icon = "★" },
    };

    /// <summary>区 3：折叠图标条。</summary>
    public IReadOnlyList<IHierarchicalMenuItem> CollapsedMenuItems { get; } = new List<IHierarchicalMenuItem>
    {
        new NavMenuItem("c-1", "首页") { Icon = "◉" },
        new NavMenuItem("c-2", "组件", new[]
        {
            new NavMenuItem("c-2-1", "Button"),
            new NavMenuItem("c-2-2", "TextBox"),
            new NavMenuItem("c-2-3", "DataGrid"),
        }) { Icon = "▣" },
        new NavMenuItem("c-3", "设置", new[]
        {
            new NavMenuItem("c-3-1", "通用"),
            new NavMenuItem("c-3-2", "安全"),
        }) { Icon = "⚙" },
        new NavMenuItem("c-4", "帮助") { Icon = "★" },
    };

    /// <summary>区 5：禁用与隐藏项。</summary>
    public IReadOnlyList<IHierarchicalMenuItem> DisabledMenuItems { get; } = new List<IHierarchicalMenuItem>
    {
        new NavMenuItem("s-1", "可用菜单") { Icon = "◉" },
        new NavMenuItem("s-2", "禁用菜单", new[]
        {
            new NavMenuItem("s-2-1", "禁用的子项"),
            new NavMenuItem("s-2-2", "隐藏的子项"),
        }) { Icon = "◆", IsDisabled = true },
        new NavMenuItem("s-3", "禁用叶子") { Icon = "▲", IsDisabled = true },
        new NavMenuItem("s-4", "隐藏节点（整树不可见）")
        {
            Icon = "■",
            Children = new System.Collections.ObjectModel.ObservableCollection<IHierarchicalMenuItem>
            {
                new NavMenuItem("s-4-1", "隐藏子树子项"),
            },
            IsVisible = false,
        },
        new NavMenuItem("s-5", "正常可用") { Icon = "★" },
    };

    /// <summary>区 6：键盘导航（与区 1 数据一致即可，独立实例避免相互干扰）。</summary>
    public IReadOnlyList<IHierarchicalMenuItem> KeyboardMenuItems { get; } = new List<IHierarchicalMenuItem>
    {
        new NavMenuItem("k-1", "首页") { Icon = "◉" },
        new NavMenuItem("k-2", "系统管理", new[]
        {
            new NavMenuItem("k-2-1", "用户管理"),
            new NavMenuItem("k-2-2", "角色管理"),
            new NavMenuItem("k-2-3", "菜单管理"),
        }) { Icon = "⚙" },
        new NavMenuItem("k-3", "业务模块", new[]
        {
            new NavMenuItem("k-3-1", "订单中心"),
            new NavMenuItem("k-3-2", "客户中心"),
        }) { Icon = "▣" },
        new NavMenuItem("k-4", "退出登录") { Icon = "✕" },
    };

    /// <summary>区 7：自定义图标与模板（Icon 为 Geometry，验证 IconTemplate 分派）。</summary>
    public IReadOnlyList<IHierarchicalMenuItem> IconMenuItems { get; } = new List<IHierarchicalMenuItem>
    {
        new NavMenuItem("t-1", "图标模板", new[]
        {
            new NavMenuItem("t-1-1", "自定义子项一"),
            new NavMenuItem("t-1-2", "自定义子项二"),
        }) { Icon = Geometry.Parse("M 10 1 L 12.5 6.5 L 18.5 7.2 L 14 11.4 L 15.3 17.3 L 10 14.3 L 4.7 17.3 L 6 11.4 L 1.5 7.2 L 7.5 6.5 Z") },
        new NavMenuItem("t-2", "模板普通项") { Icon = Geometry.Parse("M 10 1 A 9 9 0 1 1 9.99 1 Z") },
        new NavMenuItem("t-3", "模板叶子") { Icon = Geometry.Parse("M 2 2 L 18 2 L 18 18 L 2 18 Z") },
    };

    /// <summary>区 7：ItemTemplate 自定义整项渲染。</summary>
    public IReadOnlyList<IHierarchicalMenuItem> CustomTemplateMenuItems { get; } = new List<IHierarchicalMenuItem>
    {
        new NavMenuItem("u-1", "自定义条目一") { Tag = "badge-1" },
        new NavMenuItem("u-2", "自定义条目二") { Tag = "badge-2" },
        new NavMenuItem("u-3", "自定义条目三") { Tag = "badge-3" },
    };

    /// <summary>区 8：路由集成（Tag 携带路由，选中后导航）。</summary>
    public IReadOnlyList<IHierarchicalMenuItem> RouteMenuItems { get; } = new List<IHierarchicalMenuItem>
    {
        new NavMenuItem("r-1", "首页", new[]
        {
            new NavMenuItem("r-1-1", "主题演示") { Tag = Routes.ThemeDemo },
            new NavMenuItem("r-1-2", "动画演示") { Tag = Routes.AnimationDemo },
        }) { Icon = "◉" },
        new NavMenuItem("r-2", "组件", new[]
        {
            new NavMenuItem("r-2-1", "Button 演示") { Tag = Routes.ButtonDemo },
            new NavMenuItem("r-2-2", "Tooltip 演示") { Tag = Routes.TooltipDemo },
            new NavMenuItem("r-2-3", "Progress 演示") { Tag = Routes.ProgressDemo },
            new NavMenuItem("r-2-4", "Skeleton 演示") { Tag = Routes.SkeletonDemo },
        }) { Icon = "▣" },
        new NavMenuItem("r-3", "数据", new[]
        {
            new NavMenuItem("r-3-1", "Tree 测试页") { Tag = Routes.TreeTestPage },
            new NavMenuItem("r-3-2", "DataGrid 演示") { Tag = Routes.DataGridDemo },
        }) { Icon = "◆" },
        new NavMenuItem("r-4", "主题编辑器") { Icon = "⚙", Tag = Routes.ThemeEditorDemo },
    };

    /// <summary>区 10：Vertical 悬停飞出。</summary>
    public IReadOnlyList<IHierarchicalMenuItem> VerticalMenuItems { get; } = new List<IHierarchicalMenuItem>
    {
        new NavMenuItem("v-1", "首页") { Icon = "◉" },
        new NavMenuItem("v-2", "系统管理", new[]
        {
            new NavMenuItem("v-2-1", "用户管理"),
            new NavMenuItem("v-2-2", "权限管理", new[]
            {
                new NavMenuItem("v-2-2-1", "角色权限"),
                new NavMenuItem("v-2-2-2", "数据权限"),
            }) { Icon = "◆" },
        }) { Icon = "⚙" },
        new NavMenuItem("v-3", "报表中心", new[]
        {
            new NavMenuItem("v-3-1", "月度报表"),
            new NavMenuItem("v-3-2", "年度报表"),
        }) { Icon = "▣" },
        new NavMenuItem("v-4", "帮助中心") { Icon = "★" },
    };

    #endregion

    #region 命令与事件

    /// <summary>区 2：程序化选中深层节点（验证 AutoExpandParent 自动展开祖先 d-2 → d-2-2）。</summary>
    [RelayCommand]
    private void SelectDeepNode()
    {
        DefaultSelectedKey = "d-2-2-1";
    }

    /// <summary>区 2：程序化清空展开集合。</summary>
    [RelayCommand]
    private void ClearOpenKeys()
    {
        OpenKeys = new HashSet<string>();
    }

    /// <summary>区 3：切换折叠态。</summary>
    [RelayCommand]
    private void ToggleCollapsed()
    {
        IsCollapsed = !IsCollapsed;
    }

    /// <summary>区 9：切换全局主题（演示 Auto 模式热切换联动）。</summary>
    [RelayCommand]
    private void ToggleGlobalTheme()
    {
        if (Application.Current is null) return;
        IsDarkTheme = !IsDarkTheme;
        Application.Current.RequestedThemeVariant = IsDarkTheme ? ThemeVariant.Dark : ThemeVariant.Light;
    }

    /// <summary>
    /// 区 4 事件日志（SelectionChanged 转发，§16.1 模式）。
    /// </summary>
    public void LogSelection(NavMenuSelectionChangedEventArgs e)
    {
        EventLog = $"Old: {e.OldKey ?? "(null)"}  →  New: {e.NewKey ?? "(null)"}  (Source: {e.Source})";
    }

    /// <summary>
    /// 区 8 路由集成：Tag 携带路由字符串，选中后导航（§16.1 推荐模式）。
    /// </summary>
    public void OnSelectionChanged(NavMenuSelectionChangedEventArgs e)
    {
        if (e.SelectedItem?.Tag is string route && _navigationService is not null)
        {
            _navigationService.NavigateTo(route);
        }
    }

    #endregion
}
