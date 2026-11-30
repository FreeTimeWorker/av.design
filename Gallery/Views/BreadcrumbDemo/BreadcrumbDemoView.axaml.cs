using Avalonia.Controls;
using Avalonia.Interactivity;
using Av.Breadcrumb.Controls;
using Av.Breadcrumb.Events;

namespace AvGallery.Views.BreadcrumbDemo;

public partial class BreadcrumbDemoView : UserControl
{
    public BreadcrumbDemoView()
    {
        InitializeComponent();
    }

    /// <summary>区 6：ItemClicked 事件日志（Item = 原始数据项，Index = 全量索引）。</summary>
    private void OnItemClickedLog(object? sender, BreadcrumbItemClickedEventArgs e)
    {
        if (DataContext is BreadcrumbDemoViewModel vm)
        {
            vm.Log($"ItemClicked：{e.Item}（索引 {e.Index}）");
        }
    }

    /// <summary>区 5：点击省略号展开全部后，联动状态文案（IsExpanded 为只读 DirectProperty，视图联动）。</summary>
    private void OnCollapsibleEllipsisClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is AvBreadcrumb bc && DataContext is BreadcrumbDemoViewModel vm)
        {
            vm.CollapseStateText = $"已展开全部（{bc.ItemCount} 项）；修改 MaxVisible 或点击「重置折叠」恢复折叠";
        }
    }
}
