using Avalonia.Interactivity;

namespace Av.Drawer.Events;

/// <summary>
/// Drawer 即将关闭事件数据（可取消）。
/// </summary>
public class DrawerClosingEventArgs : RoutedEventArgs
{
    /// <summary>是否取消关闭。</summary>
    public bool Cancel { get; set; }

    /// <summary>
    /// 初始化 <see cref="DrawerClosingEventArgs"/> 实例。
    /// </summary>
    /// <param name="routedEvent">触发的路由事件。</param>
    /// <param name="sender">事件源。</param>
    public DrawerClosingEventArgs(RoutedEvent routedEvent, object? sender)
        : base(routedEvent, sender)
    {
        Cancel = false;
    }
}
