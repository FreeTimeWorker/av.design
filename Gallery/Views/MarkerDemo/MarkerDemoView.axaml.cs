using Avalonia.Controls;
using Avalonia.Interactivity;

namespace AvGallery.Views.MarkerDemo;

/// <summary>
/// Marker（Tag / Badge / Avatar）Demo 视图（文档 §18）。
/// 区 4 的 Tag.Closed 事件日志：默认自动移除（§4.1 事件流）；Handled 演示业务接管。
/// </summary>
public partial class MarkerDemoView : UserControl
{
    public MarkerDemoView()
    {
        InitializeComponent();
    }

    /// <summary>默认行为：触发 Closed 后控件自动从逻辑父级移除，此处仅记录日志。</summary>
    private void OnTagClosed(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MarkerDemoViewModel vm)
        {
            var tag = sender as Av.Marker.Controls.AvTag;
            vm.AppendTagCloseLog($"Closed：\"{tag?.Content}\" 已触发事件，默认自动移除");
        }
    }

    /// <summary>Handled 接管演示：设置 e.Handled = true，阻止自动移除（业务自行管理生命周期，§20 Q4）。</summary>
    private void OnTagClosedHandled(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if (DataContext is MarkerDemoViewModel vm)
        {
            var tag = sender as Av.Marker.Controls.AvTag;
            vm.AppendTagCloseLog($"Closed：\"{tag?.Content}\" 设置 Handled=true，标签保留（未移除）");
        }
    }
}
