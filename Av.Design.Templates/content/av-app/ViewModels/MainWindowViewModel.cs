using System.Collections.Generic;
using Avalonia.Controls;
using Av.Design;
using Av.NavMenu.Models;
using AvApp.Views;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AvApp.ViewModels;

/// <summary>
/// 应用主壳：左侧 AvNavMenu 导航 + 内容区页面切换 + 顶栏深色开关。
/// 页面在此处按选中键实例化（骨架向使用者直白展示切页方式；
/// 生产项目可换成 VM + DataTemplate / ViewLocator 的注册式方案）。
/// </summary>
public partial class MainWindowViewModel : ObservableObject
{
    [ObservableProperty]
    private Control? _currentPage;

    [ObservableProperty]
    private string? _selectedKey;

    /// <summary>深色模式开关（经 AvDesignHost.SetThemeVariant 重建整棵主题）。</summary>
    [ObservableProperty]
    private bool _isDark;

    /// <summary>侧边导航是否折叠为图标条（与 AvNavMenu.IsCollapsed 双向绑定）。</summary>
    [ObservableProperty]
    private bool _isNavCollapsed;

    /// <summary>侧栏列宽：展开 = 菜单 240 + 内边距 16；折叠 = 64 + 16（右侧内容区随折叠撑满）。</summary>
    public double SidebarWidth => (IsNavCollapsed ? CollapsedMenuWidth : ExpandedMenuWidth) + SidebarPadding;

    private const double SidebarPadding = 16;     // 侧栏 Border Padding 8,10 → 左右各 8
    private const double ExpandedMenuWidth = 240; // 令牌 Av.Double.NavMenu.Width
    private const double CollapsedMenuWidth = 64; // 令牌 Av.Double.NavMenu.CollapsedWidth

    partial void OnIsNavCollapsedChanged(bool value) => OnPropertyChanged(nameof(SidebarWidth));

    /// <summary>侧边栏菜单（叶子 Key 即选中键）。</summary>
    public IReadOnlyList<IHierarchicalMenuItem> MenuItems { get; }

    public MainWindowViewModel()
    {
        MenuItems = new List<IHierarchicalMenuItem>
        {
            new NavMenuItem("home", "组件速览"),
            new NavMenuItem("form", "表单示例"),
        };

        // 启动落在第一个菜单
        SelectedKey = "home";
    }

    partial void OnSelectedKeyChanged(string? value)
    {
        CurrentPage = value switch
        {
            "home" => MakePage<HomeView, HomeViewModel>(),
            "form" => MakePage<FormView, FormViewModel>(),
            _ => null,
        };
    }

    partial void OnIsDarkChanged(bool value)
    {
        AvDesignHost.SetThemeVariant(value);
    }

    private static UserControl MakePage<TView, TViewModel>()
        where TView : UserControl, new()
        where TViewModel : new()
        => new TView { DataContext = new TViewModel() };
}
