using Avalonia.Interactivity;

namespace Av.Steps.Events;

/// <summary>
/// 当前步变化事件数据（<c>AvSteps.CurrentChanged</c>，Bubble 路由）。
/// </summary>
public class CurrentChangedEventArgs : RoutedEventArgs
{
    /// <summary>变化前的 Current。</summary>
    public int OldValue { get; }

    /// <summary>变化后的 Current（已钳制）。</summary>
    public int NewValue { get; }

    /// <summary>
    /// 初始化 <see cref="CurrentChangedEventArgs"/> 实例。
    /// </summary>
    /// <param name="routedEvent">触发的路由事件。</param>
    /// <param name="sender">事件源。</param>
    /// <param name="oldValue">变化前的 <c>Current</c>。</param>
    /// <param name="newValue">变化后（已钳制）的 <c>Current</c>。</param>
    public CurrentChangedEventArgs(RoutedEvent routedEvent, object? sender, int oldValue, int newValue)
        : base(routedEvent, sender)
    {
        OldValue = oldValue;
        NewValue = newValue;
    }
}
