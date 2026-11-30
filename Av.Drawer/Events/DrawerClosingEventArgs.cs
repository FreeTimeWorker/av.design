using Avalonia.Interactivity;

namespace Av.Drawer.Events;

/// <summary>
/// Drawer 即将关闭事件数据（可取消）。
/// </summary>
public class DrawerClosingEventArgs : RoutedEventArgs
{
    /// <summary>是否取消关闭。</summary>
    public bool Cancel { get; set; }

    public DrawerClosingEventArgs(RoutedEvent routedEvent, object? sender)
        : base(routedEvent, sender)
    {
        Cancel = false;
    }
}
