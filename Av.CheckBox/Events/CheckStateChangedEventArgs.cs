using Avalonia.Interactivity;

namespace Av.CheckBox.Events;

/// <summary>
/// AvCheckBox <c>IsCheckedChanged</c> 事件参数：附带旧/新三态值。
/// </summary>
public sealed class CheckStateChangedEventArgs : RoutedEventArgs
{
    /// <summary>旧的三态值。</summary>
    public bool? OldValue { get; }

    /// <summary>新的三态值。</summary>
    public bool? NewValue { get; }

    /// <summary>创建实例。</summary>
    public CheckStateChangedEventArgs(RoutedEvent routedEvent, object source, bool? oldValue, bool? newValue)
        : base(routedEvent, source)
    {
        OldValue = oldValue;
        NewValue = newValue;
    }
}
