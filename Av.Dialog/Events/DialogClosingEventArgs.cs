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

    /// <summary>
    /// 初始化 <see cref="DialogClosingEventArgs"/> 实例。
    /// </summary>
    /// <param name="routedEvent">触发的路由事件。</param>
    /// <param name="sender">事件源。</param>
    /// <param name="result">拟定的响应结果。</param>
    public DialogClosingEventArgs(RoutedEvent routedEvent, object? sender, DialogResult result)
        : base(routedEvent, sender)
    {
        Result = result;
        Cancel = false;
    }
}
