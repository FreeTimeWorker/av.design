using Avalonia.Controls;
using Av.NavMenu.Events;

namespace AvGallery.Views.TopMenuDemo;

public partial class TopMenuDemoView : UserControl
{
    public TopMenuDemoView()
    {
        InitializeComponent();
    }

    /// <summary>区 4：SelectionChanged 转发到 ViewModel 事件日志。</summary>
    private void OnMenuSelectionChanged(object? sender, NavMenuSelectionChangedEventArgs e)
    {
        if (DataContext is TopMenuDemoViewModel vm)
        {
            vm.LogSelection(e);
        }
    }

    /// <summary>区 4：SubMenuOpened 转发到 ViewModel 事件日志。</summary>
    private void OnSubMenuOpened(object? sender, NavMenuSubMenuEventArgs e)
    {
        if (DataContext is TopMenuDemoViewModel vm)
        {
            vm.LogSubMenuOpened(e);
        }
    }

    /// <summary>区 4：SubMenuClosed 转发到 ViewModel 事件日志。</summary>
    private void OnSubMenuClosed(object? sender, NavMenuSubMenuEventArgs e)
    {
        if (DataContext is TopMenuDemoViewModel vm)
        {
            vm.LogSubMenuClosed(e);
        }
    }

    /// <summary>区 9：路由集成 —— 选中后按 Tag 路由导航（§16.1 代码转发模式）。</summary>
    private void OnRouteMenuSelectionChanged(object? sender, NavMenuSelectionChangedEventArgs e)
    {
        if (DataContext is TopMenuDemoViewModel vm)
        {
            vm.OnSelectionChanged(e);
        }
    }
}
