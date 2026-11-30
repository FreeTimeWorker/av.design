using System;
using Avalonia;
using Avalonia.Interactivity;
using Av.DatePicker.Enums;
using Av.DatePicker.Events;

namespace Av.DatePicker.Controls;

/// <summary>
/// AvTimePanel 的路由事件声明。
/// </summary>
public partial class AvTimePanel
{
    /// <summary>SelectedTime 变更时触发（值变化立即触发）。</summary>
    public static readonly RoutedEvent<TimeChangedEventArgs> SelectedTimeChangedEvent =
        RoutedEvent.Register<AvTimePanel, TimeChangedEventArgs>(
            nameof(SelectedTimeChanged),
            RoutingStrategies.Direct);

    /// <summary>用户在面板中确认选择时触发（关闭面板或点快捷）。</summary>
    public static readonly RoutedEvent<TimeChangedEventArgs> TimeSelectedEvent =
        RoutedEvent.Register<AvTimePanel, TimeChangedEventArgs>(
            nameof(TimeSelected),
            RoutingStrategies.Direct);

    /// <summary>SelectedTime 触达 MinTime 时触发。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> MinTimeReachedEvent =
        RoutedEvent.Register<AvTimePanel, RoutedEventArgs>(
            nameof(MinTimeReached),
            RoutingStrategies.Direct);

    /// <summary>SelectedTime 触达 MaxTime 时触发。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> MaxTimeReachedEvent =
        RoutedEvent.Register<AvTimePanel, RoutedEventArgs>(
            nameof(MaxTimeReached),
            RoutingStrategies.Direct);

    /// <summary>
    /// SelectedTime 变更事件。
    /// </summary>
    public event EventHandler<TimeChangedEventArgs>? SelectedTimeChanged
    {
        add => AddHandler(SelectedTimeChangedEvent, value);
        remove => RemoveHandler(SelectedTimeChangedEvent, value);
    }

    /// <summary>
    /// 用户确认选择事件。
    /// </summary>
    public event EventHandler<TimeChangedEventArgs>? TimeSelected
    {
        add => AddHandler(TimeSelectedEvent, value);
        remove => RemoveHandler(TimeSelectedEvent, value);
    }

    /// <summary>
    /// 触达最小时间事件。
    /// </summary>
    public event EventHandler<RoutedEventArgs>? MinTimeReached
    {
        add => AddHandler(MinTimeReachedEvent, value);
        remove => RemoveHandler(MinTimeReachedEvent, value);
    }

    /// <summary>
    /// 触达最大时间事件。
    /// </summary>
    public event EventHandler<RoutedEventArgs>? MaxTimeReached
    {
        add => AddHandler(MaxTimeReachedEvent, value);
        remove => RemoveHandler(MaxTimeReachedEvent, value);
    }
}