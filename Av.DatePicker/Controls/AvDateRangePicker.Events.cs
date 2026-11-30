using Avalonia;
using Avalonia.Interactivity;
using Av.DatePicker.Events;

namespace Av.DatePicker.Controls;

/// <summary>
/// AvDateRangePicker 的路由事件声明。
/// </summary>
public partial class AvDateRangePicker
{
    #region Routed Events

    /// <summary>范围变化事件。</summary>
    public static readonly RoutedEvent<DateRangeChangedEventArgs> RangeChangedEvent =
        RoutedEvent.Register<AvDateRangePicker, DateRangeChangedEventArgs>(
            nameof(RangeChanged),
            RoutingStrategies.Direct);

    /// <summary>起始日期变化事件。</summary>
    public static readonly RoutedEvent<DateChangedEventArgs> StartDateChangedEvent =
        RoutedEvent.Register<AvDateRangePicker, DateChangedEventArgs>(
            nameof(StartDateChanged),
            RoutingStrategies.Direct);

    /// <summary>结束日期变化事件。</summary>
    public static readonly RoutedEvent<DateChangedEventArgs> EndDateChangedEvent =
        RoutedEvent.Register<AvDateRangePicker, DateChangedEventArgs>(
            nameof(EndDateChanged),
            RoutingStrategies.Direct);

    /// <summary>弹出层打开事件。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> DropDownOpenedEvent =
        RoutedEvent.Register<AvDateRangePicker, RoutedEventArgs>(
            nameof(DropDownOpened),
            RoutingStrategies.Direct);

    /// <summary>弹出层关闭事件。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> DropDownClosedEvent =
        RoutedEvent.Register<AvDateRangePicker, RoutedEventArgs>(
            nameof(DropDownClosed),
            RoutingStrategies.Direct);

    #endregion

    #region 事件访问器

    /// <summary>范围变化事件。</summary>
    public event EventHandler<DateRangeChangedEventArgs>? RangeChanged
    {
        add => AddHandler(RangeChangedEvent, value);
        remove => RemoveHandler(RangeChangedEvent, value);
    }

    /// <summary>起始日期变化事件。</summary>
    public event EventHandler<DateChangedEventArgs>? StartDateChanged
    {
        add => AddHandler(StartDateChangedEvent, value);
        remove => RemoveHandler(StartDateChangedEvent, value);
    }

    /// <summary>结束日期变化事件。</summary>
    public event EventHandler<DateChangedEventArgs>? EndDateChanged
    {
        add => AddHandler(EndDateChangedEvent, value);
        remove => RemoveHandler(EndDateChangedEvent, value);
    }

    /// <summary>弹出层打开事件。</summary>
    public event EventHandler<RoutedEventArgs>? DropDownOpened
    {
        add => AddHandler(DropDownOpenedEvent, value);
        remove => RemoveHandler(DropDownOpenedEvent, value);
    }

    /// <summary>弹出层关闭事件。</summary>
    public event EventHandler<RoutedEventArgs>? DropDownClosed
    {
        add => AddHandler(DropDownClosedEvent, value);
        remove => RemoveHandler(DropDownClosedEvent, value);
    }

    #endregion
}