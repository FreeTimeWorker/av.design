using Avalonia.Interactivity;

namespace Av.Toast.Events;

/// <summary>
/// Toast 关闭事件数据。
/// </summary>
public class ToastClosedEventArgs : RoutedEventArgs
{
    /// <summary>关闭的 Toast 唯一标识。</summary>
    public string? ToastId { get; }

    /// <summary>消息类型。</summary>
    public Enums.ToastType Type { get; }

    /// <summary>关闭原因。</summary>
    public Enums.ToastCloseReason ClosedBy { get; }

    /// <summary>
    /// 创建 <see cref="ToastClosedEventArgs"/> 实例。
    /// </summary>
    public ToastClosedEventArgs(
        Avalonia.Interactivity.RoutedEvent routedEvent,
        object? sender,
        string? toastId,
        Enums.ToastType type,
        Enums.ToastCloseReason closedBy)
        : base(routedEvent, sender)
    {
        ToastId = toastId;
        Type = type;
        ClosedBy = closedBy;
    }
}
