using Avalonia.Controls;
using Av.NavMenu.Events;

namespace AvGallery.Views.NavMenuDemo;

public partial class NavMenuDemoView : UserControl
{
    public NavMenuDemoView()
    {
        InitializeComponent();
    }

    /// <summary>区 4：SelectionChanged 转发到 ViewModel 事件日志。</summary>
    private void OnMenuSelectionChanged(object? sender, NavMenuSelectionChangedEventArgs e)
    {
        if (DataContext is NavMenuDemoViewModel vm)
        {
            vm.LogSelection(e);
        }
    }

    /// <summary>区 8：路由集成 —— 选中后按 Tag 路由导航（§16.1 代码转发模式）。</summary>
    private void OnRouteMenuSelectionChanged(object? sender, NavMenuSelectionChangedEventArgs e)
    {
        if (DataContext is NavMenuDemoViewModel vm)
        {
            vm.OnSelectionChanged(e);
        }
    }
}
