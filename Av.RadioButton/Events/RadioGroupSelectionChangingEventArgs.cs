using Avalonia.Interactivity;

namespace Av.RadioButton.Events;

/// <summary>
/// AvRadioGroup <c>SelectionChanging</c> 事件参数：附带旧/新值，事件可取消。
/// <para>仅在用户交互触发的切换时触发；外部 <c>SelectedValue</c> 赋值不触发，避免绑定循环。</para>
/// </summary>
public sealed class RadioGroupSelectionChangingEventArgs : RoutedEventArgs
{
    /// <summary>旧选中值。</summary>
    public object? OldValue { get; }

    /// <summary>新选中值（候选）。</summary>
    public object? NewValue { get; }

    /// <summary>设为 <c>true</c> 可阻止本次切换。</summary>
    public bool Cancel { get; set; }

    /// <summary>创建实例。</summary>
    public RadioGroupSelectionChangingEventArgs(
        RoutedEvent routedEvent,
        object source,
        object? oldValue,
        object? newValue)
        : base(routedEvent, source)
    {
        OldValue = oldValue;
        NewValue = newValue;
    }
}
