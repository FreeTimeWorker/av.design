using Avalonia.Interactivity;
using Av.Dialog.Enums;

namespace Av.Dialog.Events;

/// <summary>
/// Dialog 关闭事件数据。
/// </summary>
public class DialogClosedEventArgs : RoutedEventArgs
{
    /// <summary>关闭的 Dialog 唯一标识。</summary>
    public string? DialogId { get; }

    /// <summary>用户响应结果。</summary>
    public DialogResult Result { get; }

    /// <summary>关闭原因。</summary>
    public DialogCloseReason CloseReason { get; }

    public DialogClosedEventArgs(
        RoutedEvent routedEvent,
        object? sender,
        string? dialogId,
        DialogResult result,
        DialogCloseReason closeReason)
        : base(routedEvent, sender)
    {
        DialogId = dialogId;
        Result = result;
        CloseReason = closeReason;
    }
}
