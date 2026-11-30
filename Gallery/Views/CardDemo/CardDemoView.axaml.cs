using System;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace AvGallery.Views.CardDemo;

/// <summary>
/// Card 卡片 Demo 视图（文档 §15，共 10 区）。
/// 区 4 的 Collapsed / Expanded 事件日志：DataContext 由导航在视图构造后注入，
/// 事件触发时取当前 DataContext 追加日志（XAML 直接挂接事件处理器）。
/// </summary>
public partial class CardDemoView : UserControl
{
    public CardDemoView()
    {
        InitializeComponent();
    }

    /// <summary>区 4：非受控卡片进入折叠态（§4 同步事件）。</summary>
    private void OnUncontrolledCollapsed(object? sender, RoutedEventArgs e)
    {
        AppendEventLog("Collapsed");
    }

    /// <summary>区 4：非受控卡片进入展开态。</summary>
    private void OnUncontrolledExpanded(object? sender, RoutedEventArgs e)
    {
        AppendEventLog("Expanded");
    }

    private void AppendEventLog(string eventName)
    {
        if (DataContext is CardDemoViewModel vm)
        {
            vm.AppendCollapseLog($"{DateTime.Now:HH:mm:ss.fff} · {eventName} 触发");
        }
    }
}
