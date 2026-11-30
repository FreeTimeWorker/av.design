using System;
using Avalonia.Interactivity;
using Av.DatePicker.Events;

namespace Av.DatePicker.Controls;

/// <summary>
/// AvDatePicker 的 9 个路由事件（Direct 策略）。
/// <para>详细规格见 <c>Av.DatePicker.md</c> §4（事件列表 / 触发时机矩阵）。</para>
/// </summary>
public partial class AvDatePicker
{
    #region SelectedDateChanged — 选中日期变更

    /// <summary><see cref="AvDatePicker.SelectedDate"/> 变化时立即触发（含受控同步），Direct 路由。</summary>
    public static readonly RoutedEvent<DateChangedEventArgs> SelectedDateChangedEvent =
        RoutedEvent.Register<AvDatePicker, DateChangedEventArgs>(
            nameof(SelectedDateChanged), RoutingStrategies.Direct);

    /// <summary><see cref="AvDatePicker.SelectedDate"/> 变更事件。</summary>
    public event EventHandler<DateChangedEventArgs>? SelectedDateChanged
    {
        add => AddHandler(SelectedDateChangedEvent, value);
        remove => RemoveHandler(SelectedDateChangedEvent, value);
    }

    #endregion

    #region DateSelected — 用户在面板中确认选择

    /// <summary>用户在面板中<strong>确认</strong>选择时触发（关闭面板或点"今天"快捷），Direct 路由。</summary>
    public static readonly RoutedEvent<DateChangedEventArgs> DateSelectedEvent =
        RoutedEvent.Register<AvDatePicker, DateChangedEventArgs>(
            nameof(DateSelected), RoutingStrategies.Direct);

    /// <summary>日期确认事件（粒度粗，仅 1 次；用于业务提交/数据持久化）。</summary>
    public event EventHandler<DateChangedEventArgs>? DateSelected
    {
        add => AddHandler(DateSelectedEvent, value);
        remove => RemoveHandler(DateSelectedEvent, value);
    }

    #endregion

    #region MonthChanged — DisplayMonth 变更

    /// <summary><see cref="AvDatePicker.DisplayMonth"/> 变更时触发，Direct 路由。</summary>
    public static readonly RoutedEvent<MonthChangedEventArgs> MonthChangedEvent =
        RoutedEvent.Register<AvDatePicker, MonthChangedEventArgs>(
            nameof(MonthChanged), RoutingStrategies.Direct);

    /// <summary>月份变更事件。</summary>
    public event EventHandler<MonthChangedEventArgs>? MonthChanged
    {
        add => AddHandler(MonthChangedEvent, value);
        remove => RemoveHandler(MonthChangedEvent, value);
    }

    #endregion

    #region DisplayModeChanged — DisplayMode 变更

    /// <summary><see cref="AvDatePicker.DisplayMode"/> 变更时触发，Direct 路由。</summary>
    public static readonly RoutedEvent<DisplayModeChangedEventArgs> DisplayModeChangedEvent =
        RoutedEvent.Register<AvDatePicker, DisplayModeChangedEventArgs>(
            nameof(DisplayModeChanged), RoutingStrategies.Direct);

    /// <summary>视图模式变更事件。</summary>
    public event EventHandler<DisplayModeChangedEventArgs>? DisplayModeChanged
    {
        add => AddHandler(DisplayModeChangedEvent, value);
        remove => RemoveHandler(DisplayModeChangedEvent, value);
    }

    #endregion

    #region DropDownOpened — 弹出层打开

    /// <summary>弹出层打开时触发，Direct 路由。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> DropDownOpenedEvent =
        RoutedEvent.Register<AvDatePicker, RoutedEventArgs>(
            nameof(DropDownOpened), RoutingStrategies.Direct);

    /// <summary>下拉打开事件。</summary>
    public event EventHandler<RoutedEventArgs>? DropDownOpened
    {
        add => AddHandler(DropDownOpenedEvent, value);
        remove => RemoveHandler(DropDownOpenedEvent, value);
    }

    #endregion

    #region DropDownClosed — 弹出层关闭

    /// <summary>弹出层关闭时触发，Direct 路由。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> DropDownClosedEvent =
        RoutedEvent.Register<AvDatePicker, RoutedEventArgs>(
            nameof(DropDownClosed), RoutingStrategies.Direct);

    /// <summary>下拉关闭事件。</summary>
    public event EventHandler<RoutedEventArgs>? DropDownClosed
    {
        add => AddHandler(DropDownClosedEvent, value);
        remove => RemoveHandler(DropDownClosedEvent, value);
    }

    #endregion

    #region MinDateReached — 触达 MinDate

    /// <summary><see cref="AvDatePicker.SelectedDate"/> 触达 <see cref="MinDate"/> 时触发，Direct 路由。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> MinDateReachedEvent =
        RoutedEvent.Register<AvDatePicker, RoutedEventArgs>(
            nameof(MinDateReached), RoutingStrategies.Direct);

    /// <summary>触达最小日期事件。</summary>
    public event EventHandler<RoutedEventArgs>? MinDateReached
    {
        add => AddHandler(MinDateReachedEvent, value);
        remove => RemoveHandler(MinDateReachedEvent, value);
    }

    #endregion

    #region MaxDateReached — 触达 MaxDate

    /// <summary><see cref="AvDatePicker.SelectedDate"/> 触达 <see cref="MaxDate"/> 时触发，Direct 路由。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> MaxDateReachedEvent =
        RoutedEvent.Register<AvDatePicker, RoutedEventArgs>(
            nameof(MaxDateReached), RoutingStrategies.Direct);

    /// <summary>触达最大日期事件。</summary>
    public event EventHandler<RoutedEventArgs>? MaxDateReached
    {
        add => AddHandler(MaxDateReachedEvent, value);
        remove => RemoveHandler(MaxDateReachedEvent, value);
    }

    #endregion

    #region ParseError — 文本解析失败

    /// <summary>文本解析失败时触发（v1.0 仅当外部代码设置 <see cref="DisplayText"/> 时），Direct 路由。</summary>
    public static readonly RoutedEvent<ParseErrorEventArgs> ParseErrorEvent =
        RoutedEvent.Register<AvDatePicker, ParseErrorEventArgs>(
            nameof(ParseError), RoutingStrategies.Direct);

    /// <summary>解析错误事件。</summary>
    public event EventHandler<ParseErrorEventArgs>? ParseError
    {
        add => AddHandler(ParseErrorEvent, value);
        remove => RemoveHandler(ParseErrorEvent, value);
    }

    #endregion
}
