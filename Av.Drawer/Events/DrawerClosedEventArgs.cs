using Avalonia.Interactivity;

namespace Av.Drawer.Events;

/// <summary>
/// Drawer 关闭事件数据。
/// </summary>
public class DrawerClosedEventArgs : RoutedEventArgs
{
    /// <summary>关闭的 Drawer 唯一标识。</summary>
    public string? DrawerId { get; }

    /// <summary>关闭原因。</summary>
    public Enums.DrawerCloseReason CloseReason { get; }

    /// <summary>
    /// 初始化 <see cref="DrawerClosedEventArgs"/> 实例。
    /// </summary>
    /// <param name="routedEvent">触发的路由事件。</param>
    /// <param name="sender">事件源。</param>
    /// <param name="drawerId">关闭的抽屉唯一标识。</param>
    /// <param name="closeReason">关闭原因。</param>
    public DrawerClosedEventArgs(
        RoutedEvent routedEvent,
        object? sender,
        string? drawerId,
        Enums.DrawerCloseReason closeReason)
        : base(routedEvent, sender)
    {
        DrawerId = drawerId;
        CloseReason = closeReason;
    }
}
