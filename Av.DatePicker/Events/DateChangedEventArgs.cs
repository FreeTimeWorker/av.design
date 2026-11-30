using System;
using Avalonia.Interactivity;

namespace Av.DatePicker.Events;

/// <summary>
/// 日期变更事件参数（<see cref="Av.DatePicker.Controls.AvCalendarPanel.DateSelected"/> / <see cref="Av.DatePicker.Controls.AvDatePicker.SelectedDateChanged"/> / <see cref="Av.DatePicker.Controls.AvDatePicker.DateSelected"/>）。
/// <para>详见 <c>Av.DatePicker.md</c> §4.1。</para>
/// </summary>
public class DateChangedEventArgs : RoutedEventArgs
{
    /// <summary>变更前的日期。</summary>
    public DateTime? OldDate { get; }

    /// <summary>变更后的日期。</summary>
    public DateTime? NewDate { get; }

    /// <summary>true: 用户触发（点击/键盘）；false: 代码或绑定触发。</summary>
    public bool IsUserInitiated { get; }

    /// <summary>变更来源枚举。</summary>
    public DateChangeSource ChangeSource { get; }

    public DateChangedEventArgs(
        RoutedEvent routedEvent,
        object? source,
        DateTime? oldDate,
        DateTime? newDate,
        DateChangeSource changeSource = DateChangeSource.Unknown,
        bool isUserInitiated = false)
        : base(routedEvent, source)
    {
        OldDate = oldDate;
        NewDate = newDate;
        ChangeSource = changeSource;
        IsUserInitiated = isUserInitiated;
    }
}
