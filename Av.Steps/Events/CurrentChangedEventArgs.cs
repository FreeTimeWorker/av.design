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

    public CurrentChangedEventArgs(RoutedEvent routedEvent, object? sender, int oldValue, int newValue)
        : base(routedEvent, sender)
    {
        OldValue = oldValue;
        NewValue = newValue;
    }
}
