using System;
using Avalonia.Interactivity;

namespace Av.DatePicker.Events;

/// <summary>
/// 月份变更事件参数（<see cref="Av.DatePicker.Controls.AvCalendarPanel.MonthChanged"/> / <see cref="Av.DatePicker.Controls.AvDatePicker.MonthChanged"/>）。
/// <para>详见 <c>Av.DatePicker.md</c> §4.1。</para>
/// </summary>
public class MonthChangedEventArgs : RoutedEventArgs
{
    /// <summary>变更前 DisplayMonth。</summary>
    public DateTime OldMonth { get; }

    /// <summary>变更后 DisplayMonth。</summary>
    public DateTime NewMonth { get; }

    /// <summary>增减的月份数（正=前进，负=后退）。</summary>
    public int MonthDelta { get; }

    /// <summary>
    /// 初始化 <see cref="MonthChangedEventArgs"/> 实例。
    /// </summary>
    /// <param name="routedEvent">触发的路由事件。</param>
    /// <param name="source">事件源。</param>
    /// <param name="oldMonth">变更前的显示月份。</param>
    /// <param name="newMonth">变更后的显示月份。</param>
    /// <param name="monthDelta">增减的月份数（正为前进，负为后退）。</param>
    public MonthChangedEventArgs(
        RoutedEvent routedEvent,
        object? source,
        DateTime oldMonth,
        DateTime newMonth,
        int monthDelta)
        : base(routedEvent, source)
    {
        OldMonth = oldMonth;
        NewMonth = newMonth;
        MonthDelta = monthDelta;
    }
}
