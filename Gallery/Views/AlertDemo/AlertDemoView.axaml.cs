using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Input;

namespace AvGallery.Views.AlertDemo;

/// <summary>
/// Alert / Result 组件 Demo 视图（文档 Av.Alert.md §15，10 区）。
/// 区 3 的 Closed 事件日志与区 4 的链接点击日志：DataContext 由导航在视图构造后注入，故在 DataContextChanged 时挂钩。
/// </summary>
public partial class AlertDemoView : UserControl
{
    private AlertDemoViewModel? _demoVm;

    public AlertDemoView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        // 导航缓存 VM 实例，重新进入页面会再次赋值 DataContext；先解绑再绑定避免重复订阅
        ClosableAlert.Closed -= OnClosableAlertClosed;

        _demoVm = DataContext as AlertDemoViewModel;
        if (_demoVm is not null)
        {
            ClosableAlert.Closed += OnClosableAlertClosed;
        }
    }

    /// <summary>区 3：ClosableAlert 关闭 → 记录 Closed 事件（§4）。</summary>
    private void OnClosableAlertClosed(object? sender, RoutedEventArgs e)
    {
        _demoVm?.AppendClosedLog();
    }

    /// <summary>区 4：链接样式文本点击 → 记录日志。</summary>
    private void OnLinkPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        _demoVm?.ShowDetailCommand?.Execute(null);
    }
}
