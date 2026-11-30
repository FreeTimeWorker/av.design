using Avalonia.Interactivity;
using Av.Dialog.Enums;

namespace Av.Dialog.Events;

/// <summary>
/// Dialog 即将关闭事件数据（可取消）。
/// </summary>
public class DialogClosingEventArgs : RoutedEventArgs
{
    /// <summary>拟定的响应结果。</summary>
    public DialogResult Result { get; set; }

    /// <summary>是否取消关闭。</summary>
    public bool Cancel { get; set; }

    public DialogClosingEventArgs(RoutedEvent routedEvent, object? sender, DialogResult result)
        : base(routedEvent, sender)
    {
        Result = result;
        Cancel = false;
    }
}
