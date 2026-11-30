using Avalonia.Interactivity;

namespace Av.RadioButton.Events;

/// <summary>
/// AvRadioGroup <c>SelectionChanged</c> 事件参数：附带旧/新值与对应原始数据项。
/// </summary>
public sealed class RadioGroupSelectionChangedEventArgs : RoutedEventArgs
{
    /// <summary>旧选中值（<c>SelectedValue</c> 变更前）。</summary>
    public object? OldValue { get; }

    /// <summary>新选中值（<c>SelectedValue</c> 变更后）。</summary>
    public object? NewValue { get; }

    /// <summary>旧选中项原始对象（解析自 <c>ItemsSource</c>）。</summary>
    public object? OldItem { get; }

    /// <summary>新选中项原始对象（解析自 <c>ItemsSource</c>）。</summary>
    public object? NewItem { get; }

    /// <summary>创建实例。</summary>
    public RadioGroupSelectionChangedEventArgs(
        RoutedEvent routedEvent,
        object source,
        object? oldValue,
        object? newValue,
        object? oldItem,
        object? newItem)
        : base(routedEvent, source)
    {
        OldValue = oldValue;
        NewValue = newValue;
        OldItem = oldItem;
        NewItem = newItem;
    }
}
