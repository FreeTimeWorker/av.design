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
