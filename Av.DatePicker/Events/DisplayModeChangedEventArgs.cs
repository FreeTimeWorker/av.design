using Avalonia.Interactivity;
using Av.DatePicker.Enums;

namespace Av.DatePicker.Events;

/// <summary>
/// 视图模式变更事件参数（<see cref="Av.DatePicker.Controls.AvCalendarPanel.DisplayModeChanged"/> / <see cref="Av.DatePicker.Controls.AvDatePicker.DisplayModeChanged"/>）。
/// <para>详见 <c>Av.DatePicker.md</c> §4.1。</para>
/// </summary>
public class DisplayModeChangedEventArgs : RoutedEventArgs
{
    /// <summary>变更前 DisplayMode。</summary>
    public DatePickerMode OldMode { get; }

    /// <summary>变更后 DisplayMode。</summary>
    public DatePickerMode NewMode { get; }

    /// <summary>
    /// 初始化 <see cref="DisplayModeChangedEventArgs"/> 实例。
    /// </summary>
    /// <param name="routedEvent">触发的路由事件。</param>
    /// <param name="source">事件源。</param>
    /// <param name="oldMode">变更前的视图模式。</param>
    /// <param name="newMode">变更后的视图模式。</param>
    public DisplayModeChangedEventArgs(
        RoutedEvent routedEvent,
        object? source,
        DatePickerMode oldMode,
        DatePickerMode newMode)
        : base(routedEvent, source)
    {
        OldMode = oldMode;
        NewMode = newMode;
    }
}
