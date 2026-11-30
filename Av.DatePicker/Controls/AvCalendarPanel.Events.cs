using System;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Av.DatePicker.Events;

namespace Av.DatePicker.Controls;

/// <summary>
/// AvCalendarPanel 的 5 个路由事件（Direct 策略）。
/// <para>详细规格见 <c>Av.DatePicker.md</c> §13.4。</para>
/// </summary>
public partial class AvCalendarPanel
{
    #region DateSelected — 用户点击单元格/快捷时触发

    /// <summary>用户点击单元格/快捷时触发（v1.0 直接触发，不区分 SelectedDateChanged），Direct 路由。</summary>
    public static readonly RoutedEvent<DateChangedEventArgs> DateSelectedEvent =
        RoutedEvent.Register<AvCalendarPanel, DateChangedEventArgs>(
            nameof(DateSelected), RoutingStrategies.Direct);

    /// <summary>用户点击单元格/快捷时触发，Direct 路由。</summary>
    public event EventHandler<DateChangedEventArgs>? DateSelected
    {
        add => AddHandler(DateSelectedEvent, value);
        remove => RemoveHandler(DateSelectedEvent, value);
    }

    #endregion

    #region MonthChanged — 标题栏翻页时触发

    /// <summary>标题栏翻页时触发，Direct 路由。</summary>
    public static readonly RoutedEvent<MonthChangedEventArgs> MonthChangedEvent =
        RoutedEvent.Register<AvCalendarPanel, MonthChangedEventArgs>(
            nameof(MonthChanged), RoutingStrategies.Direct);

    /// <summary>标题栏翻页事件。</summary>
    public event EventHandler<MonthChangedEventArgs>? MonthChanged
    {
        add => AddHandler(MonthChangedEvent, value);
        remove => RemoveHandler(MonthChangedEvent, value);
    }

    #endregion

    #region DisplayModeChanged — 视图模式切换时触发

    /// <summary>视图模式切换时触发，Direct 路由。</summary>
    public static readonly RoutedEvent<DisplayModeChangedEventArgs> DisplayModeChangedEvent =
        RoutedEvent.Register<AvCalendarPanel, DisplayModeChangedEventArgs>(
            nameof(DisplayModeChanged), RoutingStrategies.Direct);

    /// <summary>视图模式切换事件。</summary>
    public event EventHandler<DisplayModeChangedEventArgs>? DisplayModeChanged
    {
        add => AddHandler(DisplayModeChangedEvent, value);
        remove => RemoveHandler(DisplayModeChangedEvent, value);
    }

    #endregion

    #region MinDateReached — 选中触达 MinDate

    /// <summary>选中触达 <see cref="MinDate"/>，Direct 路由。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> MinDateReachedEvent =
        RoutedEvent.Register<AvCalendarPanel, RoutedEventArgs>(
            nameof(MinDateReached), RoutingStrategies.Direct);

    /// <summary>触达最小日期事件。</summary>
    public event EventHandler<RoutedEventArgs>? MinDateReached
    {
        add => AddHandler(MinDateReachedEvent, value);
        remove => RemoveHandler(MinDateReachedEvent, value);
    }

    #endregion

    #region MaxDateReached — 选中触达 MaxDate

    /// <summary>选中触达 <see cref="MaxDate"/>，Direct 路由。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> MaxDateReachedEvent =
        RoutedEvent.Register<AvCalendarPanel, RoutedEventArgs>(
            nameof(MaxDateReached), RoutingStrategies.Direct);

    /// <summary>触达最大日期事件。</summary>
    public event EventHandler<RoutedEventArgs>? MaxDateReached
    {
        add => AddHandler(MaxDateReachedEvent, value);
        remove => RemoveHandler(MaxDateReachedEvent, value);
    }

    #endregion

    #region HoverDateChanged — 鼠标悬停日期变化（用于范围预览）

    /// <summary>鼠标悬停日期变化时触发，Direct 路由。</summary>
    public static readonly RoutedEvent<DateChangedEventArgs> HoverDateChangedEvent =
        RoutedEvent.Register<AvCalendarPanel, DateChangedEventArgs>(
            nameof(HoverDateChanged), RoutingStrategies.Direct);

    /// <summary>鼠标悬停日期变化事件。</summary>
    public event EventHandler<DateChangedEventArgs>? HoverDateChanged
    {
        add => AddHandler(HoverDateChangedEvent, value);
        remove => RemoveHandler(HoverDateChangedEvent, value);
    }

    #endregion
}
