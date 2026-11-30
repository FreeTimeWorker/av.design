using Avalonia.Controls;
using Avalonia.Interactivity;
using Av.Loading.Controls;

namespace AvGallery.Views.LoadingDemo;

public partial class LoadingDemoView : UserControl
{
    public LoadingDemoView()
    {
        InitializeComponent();
    }

    /// <summary>区 6：开关变化 → 挂/卸目标卡片上的 Loading 叠加层（附当前提示文案）。</summary>
    private void OnOverlayBusyToggleClick(object? sender, RoutedEventArgs e)
        => ApplyOverlay();

    /// <summary>区 6：提示文案变化 → 同步到已显示的叠加层。</summary>
    private void OnOverlayTipChanged(object? sender, TextChangedEventArgs e)
    {
        if (OverlayBusyToggle.IsChecked == true)
        {
            ApplyOverlay();
        }
    }

    private void ApplyOverlay()
    {
        AvLoading.SetIsLoading(OverlayTarget, OverlayBusyToggle.IsChecked == true);
        AvLoading.SetTip(OverlayTarget, string.IsNullOrWhiteSpace(OverlayTipBox.Text) ? null : OverlayTipBox.Text);
    }
}
