using System;
using System.Collections.ObjectModel;
using System.Windows.Input;
using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Av.Breadcrumb.Models;

namespace AvGallery.Views.BreadcrumbDemo;

/// <summary>
/// Breadcrumb Demo ViewModel：覆盖 AvBreadcrumb 全部公开属性（文档 §15 共 7 区）。
/// </summary>
public partial class BreadcrumbDemoViewModel : ObservableObject
{
    private readonly Services.NavigationService? _navigationService;

    public BreadcrumbDemoViewModel()
    {
        InitializeCommandItems();
    }

    public BreadcrumbDemoViewModel(Services.NavigationService navigationService)
    {
        _navigationService = navigationService;
        InitializeCommandItems();
    }

    /// <summary>构造命令数据（项级 Command 引用生成的 NavigateCommand，须在构造函数内初始化）。</summary>
    private void InitializeCommandItems()
    {
        PathItems = new[]
        {
            new BreadcrumbNode("home", "首页", NavigateCommand),
            new BreadcrumbNode("category", "产品分类", NavigateCommand),
            new BreadcrumbNode("detail", "笔记本", NavigateCommand),
            new BreadcrumbNode("archived", "已归档分类", NavigateCommand, true), // IsDisabled 演示
            new BreadcrumbNode("current", "当前页面", null)
        };

        NavItems = new[]
        {
            new BreadcrumbItem { Text = "首页", Command = NavigateCommand, CommandParameter = AvGallery.RouteConfig.Routes.ButtonDemo },
            new BreadcrumbItem { Text = "产品中心", Command = NavigateCommand, CommandParameter = "产品中心" },
            new BreadcrumbItem { Text = "笔记本电脑" },
            new BreadcrumbItem { Text = "当前页" }
        };
    }

    #region 区 1：基础用法

    /// <summary>默认 "/" 分隔符 + string[] 数据源；最后一项为当前页纯文本。</summary>
    public string[] BasicItems { get; } = { "首页", "产品中心", "笔记本电脑", "ThinkPad X1 Carbon" };

    #endregion

    #region 区 2：自定义分隔符

    public string[] SeparatorItems { get; } = { "首页", "产品中心", "分类", "详情" };

    #endregion

    #region 区 3：带图标

    /// <summary>图标暂用内联 Geometry（Task X1 Av.Icons 落地后迁移）。</summary>
    public BreadcrumbItem[] IconItems { get; } =
    {
        new()
        {
            Text = "首页",
            Icon = StreamGeometry.Parse("M 3 9.5 L 8 5 L 13 9.5 V 15 H 10.5 V 11 H 5.5 V 15 H 3 Z")
        },
        new()
        {
            Text = "产品中心",
            Icon = StreamGeometry.Parse("M 3 3 H 13 V 15 H 3 Z M 3 7 H 13 M 3 11 H 13")
        },
        new()
        {
            Text = "分类",
            Icon = StreamGeometry.Parse("M 3 3 H 7 V 7 H 3 Z M 9 3 H 13 V 7 H 9 Z M 3 9 H 7 V 13 H 3 Z M 9 9 H 13 V 13 H 9 Z")
        },
        new() { Text = "当前分类" }
    };

    #endregion

    #region 区 4：对象数据源 + 路径映射

    /// <summary>对象数据源（构造函数内初始化，Command 引用 <see cref="NavigateCommand"/>）。</summary>
    public BreadcrumbNode[] PathItems { get; private set; } = Array.Empty<BreadcrumbNode>();

    #endregion

    #region 区 5：折叠

    /// <summary>可交互折叠数据源（重置命令重新赋值以复位 IsExpanded，§6.3）。</summary>
    [ObservableProperty]
    private string[] _collapseItems = { "首页", "产品中心", "笔记本电脑", "ThinkPad", "配件", "鼠标" };

    /// <summary>折叠阈值（0 = 不折叠）。</summary>
    [ObservableProperty]
    private int _collapseMaxVisible = 3;

    /// <summary>折叠状态文案（省略号点击由视图代码后置联动）。</summary>
    [ObservableProperty]
    private string _collapseStateText = "折叠中：点击 … 展开全部；修改 MaxVisible 或点击「重置折叠」恢复折叠";

    public string[] CollapseFixed3 { get; } = { "首页", "产品中心", "笔记本电脑", "ThinkPad", "配件" };
    public string[] CollapseFixed4 { get; } = { "首页", "产品中心", "笔记本电脑", "ThinkPad", "配件" };
    public string[] CollapseFixed0 { get; } = { "首页", "产品中心", "笔记本电脑", "ThinkPad", "配件" };

    [RelayCommand]
    private void ResetCollapse()
    {
        // 重新赋值 ItemsSource → 触发 IsExpanded 重置
        CollapseItems = new[] { "首页", "产品中心", "笔记本电脑", "ThinkPad", "配件", "鼠标" };
        CollapseStateText = "折叠中：点击 … 展开全部；修改 MaxVisible 或点击「重置折叠」恢复折叠";
    }

    #endregion

    #region 区 6：点击导航

    /// <summary>ItemClicked 事件日志（含命令绑定导航回调）。</summary>
    public ObservableCollection<string> Logs { get; } = new();

    /// <summary>最后一项是否可点击开关。</summary>
    [ObservableProperty]
    private bool _lastItemIsLink;

    /// <summary>全局可点击开关。</summary>
    [ObservableProperty]
    private bool _isClickableEnabled = true;

    public BreadcrumbItem[] NavItems { get; private set; } = Array.Empty<BreadcrumbItem>();

    /// <summary>追加一条事件日志（视图代码后置调用）。</summary>
    public void Log(string message)
    {
        Logs.Insert(0, $"[{DateTime.Now:HH:mm:ss}] {message}");
    }

    [RelayCommand]
    private void Navigate(object? parameter)
    {
        var route = parameter?.ToString();
        if (route == AvGallery.RouteConfig.Routes.ButtonDemo)
        {
            Log("点击「首页」→ 真实导航到 Button 演示页（Gallery 首页）");
            _navigationService?.NavigateTo(AvGallery.RouteConfig.Routes.ButtonDemo);
            return;
        }

        Log($"导航回调：{route ?? "(无参数)"}");
    }

    #endregion

    #region 区 7：主题切换

    [ObservableProperty]
    private bool _isDarkTheme;

    public string[] ThemeItems { get; } = { "首页", "产品中心", "笔记本电脑", "ThinkPad X1 Carbon" };

    [RelayCommand]
    private void ToggleTheme()
    {
        if (Application.Current is null) return;

        IsDarkTheme = !IsDarkTheme;
        Application.Current.RequestedThemeVariant = IsDarkTheme ? ThemeVariant.Dark : ThemeVariant.Light;
    }

    #endregion
}

/// <summary>
/// 对象数据源演示模型（区 4）：TextPath="Name" / CommandPath="Command" / CommandParameterPath="Id" / IsDisabledPath="IsDisabled"。
/// </summary>
public sealed record BreadcrumbNode(string Id, string Name, ICommand? Command, bool IsDisabled = false);
