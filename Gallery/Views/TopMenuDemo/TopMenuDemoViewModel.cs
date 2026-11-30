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

namespace AvGallery.Views.TopMenuDemo;

/// <summary>
/// TopMenu Demo 视图模型（§18：9 个演示区）。
/// 双构造函数：parameterless（设计器）+ NavigationService（路由集成区 9）。
/// </summary>
public partial class TopMenuDemoViewModel : ObservableObject
{
    private readonly Services.NavigationService? _navigationService;

    public TopMenuDemoViewModel() { }

    public TopMenuDemoViewModel(Services.NavigationService navigationService)
    {
        _navigationService = navigationService;
        _isDarkTheme = Application.Current?.ActualThemeVariant == ThemeVariant.Dark;
    }

    #region 绑定属性

    /// <summary>区 4 选中键（TwoWay 演示）。</summary>
    [ObservableProperty]
    private string? _selectedKey;

    /// <summary>区 4 弹出链集合（TwoWay 演示）。</summary>
    [ObservableProperty]
    private IReadOnlySet<string>? _openKeys;

    /// <summary>区 4 弹出链只读展示（OpenKeys 变化联动）。</summary>
    [ObservableProperty]
    private string _openKeysText = "(空)";

    partial void OnOpenKeysChanged(IReadOnlySet<string>? value)
    {
        OpenKeysText = value == null || value.Count == 0
            ? "(空)"
            : string.Join(", ", value);
    }

    /// <summary>区 4 AutoExpandParent 开关。</summary>
    [ObservableProperty]
    private bool _autoExpandParent = true;

    /// <summary>区 4 事件日志（SelectionChanged / SubMenuOpened / SubMenuClosed 转发）。</summary>
    [ObservableProperty]
    private string _eventLog = string.Empty;

    /// <summary>区 8 菜单自身主题模式。</summary>
    [ObservableProperty]
    private NavigationThemeMode _themeMode = NavigationThemeMode.Auto;

    /// <summary>区 8 全局暗色。</summary>
    [ObservableProperty]
    private bool _isDarkTheme;

    /// <summary>区 9 路由选中键（独立，避免与区 4 冲突）。</summary>
    [ObservableProperty]
    private string? _routeSelectedKey;

    /// <summary>区 8 主题模式单选辅助（RadioButton 双向绑定；setter 仅在 true 时生效）。</summary>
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

    #endregion

    #region 菜单数据

    /// <summary>区 1：基础水平（Trigger=Hover 默认，三层嵌套）。</summary>
    public IReadOnlyList<IHierarchicalMenuItem> BasicMenuItems { get; } = new List<IHierarchicalMenuItem>
    {
        new NavMenuItem("z1-1", "首页") { Icon = "◉" },
        new NavMenuItem("z1-2", "产品", new[]
        {
            new NavMenuItem("z1-2-1", "产品列表"),
            new NavMenuItem("z1-2-2", "产品分类", new[]
            {
                new NavMenuItem("z1-2-2-1", "电子产品"),
                new NavMenuItem("z1-2-2-2", "家居用品"),
            }) { Icon = "◆" },
            new NavMenuItem("z1-2-3", "产品上架"),
        }) { Icon = "▣" },
        new NavMenuItem("z1-3", "报表", new[]
        {
            new NavMenuItem("z1-3-1", "销售报表"),
            new NavMenuItem("z1-3-2", "库存报表"),
        }) { Icon = "📊" },
        new NavMenuItem("z1-4", "关于") { Icon = "★" },
    };

    /// <summary>区 2：悬停展开（Trigger=Hover 显式，级联嵌套）。</summary>
    public IReadOnlyList<IHierarchicalMenuItem> HoverMenuItems { get; } = new List<IHierarchicalMenuItem>
    {
        new NavMenuItem("z2-1", "工作台") { Icon = "◉" },
        new NavMenuItem("z2-2", "系统管理", new[]
        {
            new NavMenuItem("z2-2-1", "用户管理"),
            new NavMenuItem("z2-2-2", "权限管理", new[]
            {
                new NavMenuItem("z2-2-2-1", "角色权限"),
                new NavMenuItem("z2-2-2-2", "数据权限"),
                new NavMenuItem("z2-2-2-3", "操作日志"),
            }) { Icon = "◆" },
            new NavMenuItem("z2-2-3", "菜单管理"),
        }) { Icon = "⚙" },
        new NavMenuItem("z2-3", "帮助中心") { Icon = "★" },
    };

    /// <summary>区 3：点击展开（Trigger=Click）。</summary>
    public IReadOnlyList<IHierarchicalMenuItem> ClickMenuItems { get; } = new List<IHierarchicalMenuItem>
    {
        new NavMenuItem("z3-1", "文件") { Icon = "📁" },
        new NavMenuItem("z3-2", "编辑", new[]
        {
            new NavMenuItem("z3-2-1", "撤销"),
            new NavMenuItem("z3-2-2", "重做"),
            new NavMenuItem("z3-2-3", "剪切 / 复制 / 粘贴", new[]
            {
                new NavMenuItem("z3-2-3-1", "剪切"),
                new NavMenuItem("z3-2-3-2", "复制"),
                new NavMenuItem("z3-2-3-3", "粘贴"),
            }) { Icon = "◆" },
        }) { Icon = "✎" },
        new NavMenuItem("z3-3", "视图") { Icon = "▦" },
        new NavMenuItem("z3-4", "窗口") { Icon = "▣" },
    };

    /// <summary>区 4：选中态与事件（独立数据，含禁用项与深层节点）。</summary>
    public IReadOnlyList<IHierarchicalMenuItem> EventMenuItems { get; } = new List<IHierarchicalMenuItem>
    {
        new NavMenuItem("z4-1", "仪表盘") { Icon = "◉" },
        new NavMenuItem("z4-2", "业务中心", new[]
        {
            new NavMenuItem("z4-2-1", "订单管理"),
            new NavMenuItem("z4-2-2", "客户管理", new[]
            {
                new NavMenuItem("z4-2-2-1", "客户列表"),
                new NavMenuItem("z4-2-2-2", "客户分组"),
            }) { Icon = "◆" },
        }) { Icon = "▣" },
        new NavMenuItem("z4-3", "已禁用菜单", new[]
        {
            new NavMenuItem("z4-3-1", "禁用的子项"),
        }) { Icon = "⚙", IsDisabled = true },
        new NavMenuItem("z4-4", "设置") { Icon = "★" },
    };

    /// <summary>区 5：禁用与隐藏。</summary>
    public IReadOnlyList<IHierarchicalMenuItem> DisabledMenuItems { get; } = new List<IHierarchicalMenuItem>
    {
        new NavMenuItem("z5-1", "可用菜单") { Icon = "◉" },
        new NavMenuItem("z5-2", "禁用菜单", new[]
        {
            new NavMenuItem("z5-2-1", "禁用的子项"),
        }) { Icon = "◆", IsDisabled = true },
        new NavMenuItem("z5-3", "禁用叶子") { Icon = "▲", IsDisabled = true },
        new NavMenuItem("z5-4", "隐藏节点（整树不可见）")
        {
            Icon = "■",
            Children = new System.Collections.ObjectModel.ObservableCollection<IHierarchicalMenuItem>
            {
                new NavMenuItem("z5-4-1", "隐藏子树子项"),
            },
            IsVisible = false,
        },
        new NavMenuItem("z5-5", "正常可用") { Icon = "★" },
    };

    /// <summary>区 6：键盘导航（与区 1 数据一致即可，独立实例避免相互干扰）。</summary>
    public IReadOnlyList<IHierarchicalMenuItem> KeyboardMenuItems { get; } = new List<IHierarchicalMenuItem>
    {
        new NavMenuItem("z6-1", "首页") { Icon = "◉" },
        new NavMenuItem("z6-2", "系统管理", new[]
        {
            new NavMenuItem("z6-2-1", "用户管理"),
            new NavMenuItem("z6-2-2", "角色管理"),
            new NavMenuItem("z6-2-3", "菜单管理"),
        }) { Icon = "⚙" },
        new NavMenuItem("z6-3", "业务模块", new[]
        {
            new NavMenuItem("z6-3-1", "订单中心"),
            new NavMenuItem("z6-3-2", "客户中心"),
        }) { Icon = "▣" },
        new NavMenuItem("z6-4", "退出登录") { Icon = "✕" },
    };

    /// <summary>区 7：自定义图标（Geometry / string 字体图标混合，验证 §6.3 默认分派）。</summary>
    public IReadOnlyList<IHierarchicalMenuItem> IconMenuItems { get; } = new List<IHierarchicalMenuItem>
    {
        new NavMenuItem("z7-1", "星形图标", new[]
        {
            new NavMenuItem("z7-1-1", "星形子项一"),
            new NavMenuItem("z7-1-2", "星形子项二"),
        }) { Icon = Geometry.Parse("M 10 1 L 12.5 6.5 L 18.5 7.2 L 14 11.4 L 15.3 17.3 L 10 14.3 L 4.7 17.3 L 6 11.4 L 1.5 7.2 L 7.5 6.5 Z") },
        new NavMenuItem("z7-2", "圆形图标", new[]
        {
            new NavMenuItem("z7-2-1", "圆形子项一"),
            new NavMenuItem("z7-2-2", "圆形子项二"),
        }) { Icon = Geometry.Parse("M 10 1 A 9 9 0 1 1 9.99 1 Z") },
        new NavMenuItem("z7-3", "方形图标") { Icon = Geometry.Parse("M 2 2 L 18 2 L 18 18 L 2 18 Z") },
        new NavMenuItem("z7-4", "字体图标") { Icon = "⚙" },
    };

    /// <summary>区 8：主题切换（与区 1 数据一致即可，独立实例）。</summary>
    public IReadOnlyList<IHierarchicalMenuItem> ThemeMenuItems { get; } = new List<IHierarchicalMenuItem>
    {
        new NavMenuItem("z8-1", "首页") { Icon = "◉" },
        new NavMenuItem("z8-2", "系统管理", new[]
        {
            new NavMenuItem("z8-2-1", "用户管理"),
            new NavMenuItem("z8-2-2", "角色管理"),
        }) { Icon = "⚙" },
        new NavMenuItem("z8-3", "报表中心", new[]
        {
            new NavMenuItem("z8-3-1", "月度报表"),
            new NavMenuItem("z8-3-2", "年度报表"),
        }) { Icon = "▣" },
        new NavMenuItem("z8-4", "帮助中心") { Icon = "★" },
    };

    /// <summary>区 9：路由集成（Tag 携带路由，选中后导航）。</summary>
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
            new NavMenuItem("r-2-5", "NavMenu 演示") { Tag = Routes.NavMenuDemo },
        }) { Icon = "▣" },
        new NavMenuItem("r-3", "数据", new[]
        {
            new NavMenuItem("r-3-1", "Tree 测试页") { Tag = Routes.TreeTestPage },
        }) { Icon = "◆" },
        new NavMenuItem("r-4", "主题编辑器") { Icon = "⚙", Tag = Routes.ThemeEditorDemo },
    };

    #endregion

    #region 命令与事件

    /// <summary>区 4：程序化选中深层节点 z4-2-2-1（验证 AutoExpandParent 自动打开弹出链）。</summary>
    [RelayCommand]
    private void SelectDeepNode()
    {
        SelectedKey = "z4-2-2-1";
    }

    /// <summary>区 4：清空选中。</summary>
    [RelayCommand]
    private void ClearSelection()
    {
        SelectedKey = null;
    }

    /// <summary>区 4：程序化清空弹出链。</summary>
    [RelayCommand]
    private void ClearOpenKeys()
    {
        OpenKeys = new HashSet<string>();
    }

    /// <summary>区 8：切换全局主题（演示 Auto 模式热切换联动）。</summary>
    [RelayCommand]
    private void ToggleGlobalTheme()
    {
        if (Application.Current is null) return;
        IsDarkTheme = !IsDarkTheme;
        Application.Current.RequestedThemeVariant = IsDarkTheme ? ThemeVariant.Dark : ThemeVariant.Light;
    }

    /// <summary>
    /// 区 4 事件日志（SelectionChanged / SubMenuOpened / SubMenuClosed 转发，§16 模式）。
    /// </summary>
    public void LogSelection(NavMenuSelectionChangedEventArgs e)
    {
        EventLog = $"选中变化  Old: {e.OldKey ?? "(null)"}  →  New: {e.NewKey ?? "(null)"}  (Source: {e.Source})";
    }

    /// <summary>
    /// 区 4 事件日志：子菜单打开。
    /// </summary>
    public void LogSubMenuOpened(NavMenuSubMenuEventArgs e)
    {
        EventLog = $"子菜单打开  Key: {e.Key}  Title: {e.Item.Title}";
    }

    /// <summary>
    /// 区 4 事件日志：子菜单关闭。
    /// </summary>
    public void LogSubMenuClosed(NavMenuSubMenuEventArgs e)
    {
        EventLog = $"子菜单关闭  Key: {e.Key}  Title: {e.Item.Title}";
    }

    /// <summary>
    /// 区 9 路由集成：Tag 携带路由字符串，选中后导航（§16.1 推荐模式）。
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
