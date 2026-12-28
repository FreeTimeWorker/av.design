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

    /// <summary>
    /// 初始化 <see cref="DateChangedEventArgs"/> 实例。
    /// </summary>
    /// <param name="routedEvent">触发的路由事件。</param>
    /// <param name="source">事件源。</param>
    /// <param name="oldDate">变更前的日期。</param>
    /// <param name="newDate">变更后的日期。</param>
    /// <param name="changeSource">变更来源。</param>
    /// <param name="isUserInitiated">是否为用户主动触发。</param>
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
