using System;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.Threading;
using Av.TextBox.Controls;

namespace AvGallery.Views.Shared;

public partial class AppShellView : UserControl
{
    public AppShellView()
    {
        InitializeComponent();
        PageHost.PropertyChanged += OnPageHostPropertyChanged;
    }

    /// <summary>切换 Demo 页面时让内容区淡入，弱化页面构建/首次绘制造成的“硬切换”。</summary>
    private void OnPageHostPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property != ContentControl.ContentProperty) return;
        if (!IsVisible) return;

        PageHost.Transitions = new Transitions();
        PageHost.Opacity = 0;
        Dispatcher.UIThread.Post(() =>
        {
            PageHost.Transitions = new Transitions
            {
                new DoubleTransition
                {
                    Property = OpacityProperty,
                    Duration = TimeSpan.FromMilliseconds(150),
                },
            };
            PageHost.Opacity = 1;
        }, DispatcherPriority.Render);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        App.ThemeService.ThemeChanged += OnThemeChanged;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        App.ThemeService.ThemeChanged -= OnThemeChanged;
        base.OnDetachedFromVisualTree(e);
    }

    /// <summary>主题切换时给内容区一个轻微淡入，避免颜色瞬变过于生硬（Web 端跳过，避免与重绘叠加造成卡顿感）。</summary>
    private void OnThemeChanged(ThemeVariant variant)
    {
        if (!IsVisible || OperatingSystem.IsBrowser()) return;
        Root.Transitions = new Transitions();
        Root.Opacity = 0.55;
        Dispatcher.UIThread.Post(() =>
        {
            Root.Transitions = new Transitions
            {
                new DoubleTransition
                {
                    Property = OpacityProperty,
                    Duration = TimeSpan.FromMilliseconds(180),
                },
            };
            Root.Opacity = 1;
        }, DispatcherPriority.Render);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled) return;

        if (e.Key == Key.K && e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            this.FindControl<AvTextBox>("SearchBox")?.Focus();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape
                 && DataContext is AppShellViewModel vm
                 && !string.IsNullOrEmpty(vm.SearchText)
                 && this.FindControl<AvTextBox>("SearchBox") is { } box)
        {
            vm.SearchText = null;
            box.Focus();
            e.Handled = true;
        }
    }
}
