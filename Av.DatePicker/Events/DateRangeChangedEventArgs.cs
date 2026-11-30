using System;
using Avalonia.Interactivity;

namespace Av.DatePicker.Events;

/// <summary>
/// 日期范围变化事件参数。
/// </summary>
public class DateRangeChangedEventArgs : RoutedEventArgs
{
    /// <summary>旧起始日期。</summary>
    public DateTime? OldStartDate { get; }

    /// <summary>新起始日期。</summary>
    public DateTime? NewStartDate { get; }

    /// <summary>旧结束日期。</summary>
    public DateTime? OldEndDate { get; }

    /// <summary>新结束日期。</summary>
    public DateTime? NewEndDate { get; }

    /// <summary>
    /// 初始化 <see cref="DateRangeChangedEventArgs"/> 实例。
    /// </summary>
    public DateRangeChangedEventArgs(
        RoutedEvent routedEvent,
        object source,
        DateTime? oldStartDate,
        DateTime? newStartDate,
        DateTime? oldEndDate,
        DateTime? newEndDate)
        : base(routedEvent, source)
    {
        OldStartDate = oldStartDate;
        NewStartDate = newStartDate;
        OldEndDate = oldEndDate;
        NewEndDate = newEndDate;
    }
}